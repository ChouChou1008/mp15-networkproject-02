using UnityEngine;
using UnityEngine.Rendering;

// 물체 하나의 잉크를 화면에 그린다. 칸과 점수는 다루지 않는다.
// 물체에 붙이는 컴포넌트가 아니라 일반 클래스이다. PaintManager가 칠할 물체마다 하나씩 만든다.
// 잉크가 묻은 곳을 마스크 텍스처에 그려 두고, 물체의 셰이더가 마스크를 읽어 잉크를 보여 준다.
public class InkSurface
{
    // TODO: 셰이더에 넘길 값의 이름을 Shader.PropertyToID로 바꿔 static readonly 필드에 둔다.
    // 브러시: _BrushStart(w에 반지름), _BrushEnd, _BrushNormal, _BrushHardness, _BrushColor
    // 표면: _InkMask, _InkTiling, _InkTiling2

    private readonly Renderer _renderer;
    private readonly Material _brushMaterial;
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
        // TODO 1: 마스크가 없으면 CreateMask를 부른다. 처음 칠할 때 만들어야 메모리를 아낀다.
        // TODO 2: _commandBuffer를 비우고 그릴 대상을 _mask로 정한다.
        // TODO 3: 브러시 값을 셰이더에 넘긴다.
        // TODO 4: 서브 메시마다 DrawRenderer로 그리고 Graphics.ExecuteCommandBuffer로 실행한다.
    }

    // 잉크를 모두 지운다.
    public void Clear()
    {
        // TODO 1: 마스크가 없으면 한 번도 칠하지 않은 표면이므로 끝낸다.
        // TODO 2: 마스크를 투명한 색(Color.clear)으로 채운다.
    }

    // 직접 만든 것은 자동으로 지워지지 않는다. 일반 클래스에는 OnDestroy가 없으므로 PaintManager가 부른다.
    public void Release()
    {
        // TODO: _mask, _commandBuffer, 복사된 머티리얼을 해제한다. 마스크를 만든 적이 없으면 할 일이 없다.
    }

    private void CreateMask()
    {
        // TODO 1: _commandBuffer와 _maskSize 크기의 _mask를 만든다.
        // TODO 2: Clear로 마스크를 비운다. 새 RenderTexture에는 쓰레기 값이 있을 수 있다.
        // TODO 3: 물체의 머티리얼(_renderer.materials)에 마스크를 연결한다.
        //         브러시가 UV2로 칠하면(_USEUV2 키워드) 물체도 같은 키워드를 켜야 잉크가 제자리에 보인다.
    }
}
