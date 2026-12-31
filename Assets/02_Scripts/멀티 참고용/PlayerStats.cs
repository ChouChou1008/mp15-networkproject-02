using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
using TMPro;

namespace MultiReference
{
    public class PlayerStats : NetworkBehaviour
    {
        [SerializeField]private int _defaultHealth;
    
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _healthText;
        private NetworkVariable<int> _score = new(0);
        private NetworkVariable<int> _health = new();

        public int Score => _score.Value;
        public int Health => _health.Value;
    
        public event Action OnDied;
    

        public override void OnNetworkSpawn()
        {
            // Value 변환에 대한 가능 바인딩
            // 초기화
            InitStats();
            BindHealthChanged();
            InitDisplay();
        }

        public override void OnNetworkDespawn()
        {
            // 바인드 풀기
            UnbindHealthChanged();
        }

        private void InitStats()
        {
            ResetHealth();
        }

        public void ResetHealth()
        {
            if(!IsServer) return;
            _health.Value = _defaultHealth;
            ShowHealth(_health.Value);
        }
    

        public void TakeDamage(int damage)
        {
            if(!IsServer) return;
        
            _health.Value = Mathf.Clamp(_health.Value - damage, 0, _defaultHealth);

            ShowHealth(_health.Value);
        
            if (_health.Value > 0) return;
            OnDied?.Invoke();
        }
        // 채력을 만들어서 서버가 채력을 감소하는 방향

        public void AddScore(int amount)
        {
            if (!IsServer) return;
            _score.Value += amount;
        }
    
        private void BindHealthChanged()
        {
            _score.OnValueChanged += HandleScoreChanged;
        }

        private void UnbindHealthChanged()
        {
            _score.OnValueChanged -= HandleScoreChanged;
        }

        private void HandleScoreChanged(int previous, int current)//이전 값과 새로운 값
        {
            ShowScore(current);
        }

        private void InitDisplay()
        {
            ShowScore(Score);
            ShowHealth(Health);
        }
        private void ShowScore(int score)
        {
           _scoreText.text = $"{score} ";
        }

        private void ShowHealth(int health)
        {
            _healthText.text = $"{health}";
        }
    

    }
}
