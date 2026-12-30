using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 물체 하나의 잉크를 화면에 그린다. 칸과 점수는 다루지 않는다.
// 물체에 붙이는 컴포넌트가 아니라 일반 클래스이다. PaintManager가 칠할 물체마다 하나씩 만든다.
// 잉크가 묻은 곳을 마스크 텍스처에 그려 두고, 물체의 셰이더가 마스크를 읽어 잉크를 보여 준다.
public class InkSurface
{
    // 셰이더에 넘길 값의 이름을 번호로 바꿔 둔다. 칠할 때마다 문자열로 찾지 않기 위해서이다.
    
    /*---------------- 브러시 -----------------------*/
    private static readonly int BRUSH_START_ID = Shader.PropertyToID("_BrushStart");
    private static readonly int BRUSH_END_ID = Shader.PropertyToID("_BrushEnd");
    private static readonly int BRUSH_NORMAL_ID = Shader.PropertyToID("_BrushNormal");
    private static readonly int BRUSH_HARDNESS_ID = Shader.PropertyToID("_BrushHardness");
    private static readonly int BRUSH_COLOR_ID = Shader.PropertyToID("_BrushColor");
    
    /*---------------- 마스크 -----------------------*/
    private static readonly int INK_MASK_ID = Shader.PropertyToID("_InkMask");
    private static readonly int INK_TILING_ID = Shader.PropertyToID("_InkTiling");
    private static readonly int INK_TILING2_ID = Shader.PropertyToID("_InkTiling2");

    /*---------------- UV2 -----------------------*/
    private const string USE_UV2_ID = "_USEUV2";


    /*---------------- 일반 필드 -----------------------*/
    private readonly Renderer _renderer;
    private readonly Material _brushMaterial;
    private readonly List<Material> _materialsList = new();
    private readonly int _maskSize;
    private RenderTexture _mask;
    private CommandBuffer _commandBuffer;


    public InkSurface(Renderer renderer, Material brushMaterial, int maskSize)
    {
        _renderer = renderer;
        _brushMaterial = brushMaterial;
        _maskSize = maskSize;
    }

    // start와 end를 이은 선분 둘레에 잉크를 그린다. 두 위치가 같으면 원이 된다.
    public void Paint(Vector3 start, Vector3 end, Vector3 normal, float radius, Color color)
    {
        // 마스크는 처음 칠할 때 만든다. 칠하지 않는 물체의 메모리를 아낀다.
        if (_mask == null) CreateMask();

        // 실행한 뒤에도 명령이 남아 있으므로 비우고 시작한다.
        _commandBuffer.Clear();
        _commandBuffer.SetRenderTarget(_mask);

        // 브러시 머티리얼은 모든 물체가 함께 쓰므로 칠할 때마다 값을 넣는다.
        _brushMaterial.SetVector(BRUSH_START_ID, new Vector4(start.x, start.y, start.z, radius));
        _brushMaterial.SetVector(BRUSH_END_ID, new Vector4(end.x, end.y, end.z, radius));
        _brushMaterial.SetVector(BRUSH_NORMAL_ID, new Vector4(normal.x, normal.y, normal.z, 0f));
        _brushMaterial.SetFloat(BRUSH_HARDNESS_ID, 0.5f);
        _brushMaterial.SetColor(BRUSH_COLOR_ID, color);
        
        // 서브 메시를 모두 그려야 물체 전체에 잉크가 묻는다.
        for(int i = 0; i < _renderer.sharedMaterials.Length; i++)
        {
            _commandBuffer.DrawRenderer(_renderer, _brushMaterial, i);
        }

        Graphics.ExecuteCommandBuffer(_commandBuffer);

    }

    // 잉크를 모두 지운다.
    public void Clear()
    {
        // 마스크가 없으면 한 번도 칠하지 않은 표면이다.
        if (_mask == null) return;

        // 투명한 색으로 채우면 잉크가 없는 상태가 된다.
        _commandBuffer.Clear();
        _commandBuffer.SetRenderTarget(_mask);
        _commandBuffer.ClearRenderTarget(false, true, Color.clear);

        Graphics.ExecuteCommandBuffer(_commandBuffer);
    }


    // 직접 만든 것은 자동으로 지워지지 않는다. 일반 클래스에는 OnDestroy가 없으므로 PaintManager가 부른다.
    public void Release()
    {
        // 마스크를 만든 적이 없으면 해제할 것도 없다.
        if (_mask == null) return;

        _mask.Release();
        _commandBuffer.Release();

        Object.Destroy(_mask);

        for (int i = 0; i < _materialsList.Count; i++)
        {
            Object.Destroy(_materialsList[i]);
        }
    }

    private void CreateMask()
    {
        _commandBuffer = new();
        _mask = new RenderTexture(_maskSize, _maskSize, 0);

        // 새 RenderTexture에는 쓰레기 값이 있을 수 있어 비우고 시작한다.
        Clear();

        // materials를 읽으면 이 물체 전용 복사본이 생긴다. Release에서 없애도록 기억해 둔다.
        // 브러시와 같은 UV로 읽어야 잉크가 제자리에 보인다.

        for (int i = 0; i < _renderer.materials.Length; i++)
        {
            if (_brushMaterial.IsKeywordEnabled(USE_UV2_ID))
            {
                _renderer.materials[i].EnableKeyword(USE_UV2_ID);
            }
            _renderer.materials[i].SetTexture(INK_MASK_ID, _mask);
            _materialsList.Add(_renderer.materials[i]);
        }
    }
}
