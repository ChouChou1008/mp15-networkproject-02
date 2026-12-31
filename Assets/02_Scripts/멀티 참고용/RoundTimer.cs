using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MultiReference
{
    public class RoundTimer : NetworkBehaviour
    {
        [SerializeField] private string _resultSceneName;
        [SerializeField] private string _gameSceneName;
    
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private int _roundSceconds;

        private NetworkVariable<int> _remainingSeconds = new(0);
    
        private Coroutine _countdownRoutine;

        public override void OnNetworkSpawn()
        {
            // 특정 조건이 만족되면 타이머 시작
            // 남은 시간 변하면 -> UI 반영해주기 위해 이벤트 구독처리
            // UI에 시간 초기값 넣어주기
            BindValueEvents();
            InitServerTimer();
            InitDisplay();
        }

        public override void OnNetworkDespawn()
        {
            StopCountDown();
            UnbindValueEvents();
            UnbindSceneEvents();
        }

        private void InitServerTimer()
        {
            if (!IsServer) return;
            _remainingSeconds.Value = _roundSceconds;
            BindSceneEvents();
            // 씬 로드 완료 이벤트 구독.
        }

        private void BindSceneEvents()
        {
            NetworkManager.SceneManager.OnLoadEventCompleted += HandleLoadEventCompleted;
        }

        private void UnbindSceneEvents()
        {
            if(!IsServer) return;
            if (NetworkManager.SceneManager == null) return;
        
            NetworkManager.SceneManager.OnLoadEventCompleted -= HandleLoadEventCompleted;

        }

        private void HandleLoadEventCompleted(string sceneName,LoadSceneMode loadSceneMode ,
            List<ulong> clientsCompleted,List<ulong> clientsTimeOut)
        {
            if (sceneName != _gameSceneName) return;
            // 카운트다운 코루틴 실행.
            StartCountDown();
        }

        private void StartCountDown()
        {
            if (_countdownRoutine != null) return;
            _countdownRoutine = StartCoroutine(CountdownRoutine());
        }

        private void StopCountDown()
        {
            if (_countdownRoutine == null) return; 
            StopCoroutine(_countdownRoutine);
            _countdownRoutine = null;
        }
    
        private void BindValueEvents()
        {
            _remainingSeconds.OnValueChanged +=  HandleRemainingSecondsChanged;
        }

        private void UnbindValueEvents()
        {
            _remainingSeconds.OnValueChanged -=  HandleRemainingSecondsChanged;
        }
        private void HandleRemainingSecondsChanged(int previousValue, int curr)
        { 
            ShowRemainingSeconds(curr);
        }

        private void ShowRemainingSeconds(int sec)
        {
            _timerText.text = $"Time :{sec}";
        }

        private void InitDisplay()
        {
            ShowRemainingSeconds(_roundSceconds);
        }

        private IEnumerator CountdownRoutine()
        {
            WaitForSeconds wait = new(1f);
            while (_remainingSeconds.Value > 0)
            {
                yield return wait;
                _remainingSeconds.Value--;
            }

            _countdownRoutine = null;
            // 결과 씬 로드
            LoadResultScene();
        }
    
        private void LoadResultScene()
        {
            SceneEventProgressStatus status = NetworkManager.SceneManager.LoadScene(_resultSceneName,LoadSceneMode.Single);

            if (status == SceneEventProgressStatus.Started) return;
            Debug.LogWarning($"RoundTimer: 결과 씬 로드 실패 -{status}");
        }
    
    }
}
