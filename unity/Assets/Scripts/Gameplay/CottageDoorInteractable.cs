using AlchemyForest.Core;
using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class CottageDoorInteractable : MonoBehaviour, IInteractable
    {
        public float OpenAngleDegrees = -96.0f;
        public float AutoOpenRadius = 2.65f;
        public float AutoCloseRadius = 4.2f;

        private bool _isOpen;
        private bool _manuallyClosed;
        private float _closedYaw;
        private float _currentAngle;
        private Transform _playerTransform;
        private BoxCollider _doorCol;

        public string InteractionPrompt => _isOpen ? "[E] Close Cottage Door" : "[E] Open Cottage Door";
        public Transform FocusAnchor => transform;

        private void Awake()
        {
            _closedYaw = transform.localEulerAngles.y;
            _doorCol = GetComponent<BoxCollider>();
        }

        private void Start()
        {
            PlayerAlchemistController player = FindFirstObjectByType<PlayerAlchemistController>();
            if (player != null)
            {
                _playerTransform = player.transform;
            }
        }

        public void Interact(PlayerAlchemistController player)
        {
            _isOpen = !_isOpen;
            _manuallyClosed = !_isOpen;
            AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.DoorCreak, transform.position, 0.08f);
        }

        private void Update()
        {
            if (_playerTransform != null)
            {
                float d = Vector3.Distance(_playerTransform.position, transform.position);
                if (d < AutoOpenRadius && !_isOpen && !_manuallyClosed)
                {
                    _isOpen = true;
                    AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.DoorCreak, transform.position, 0.06f, 0.85f);
                }
                else if (d > AutoCloseRadius)
                {
                    _manuallyClosed = false;
                    if (_isOpen)
                    {
                        _isOpen = false;
                        AlchemyAudioManager.Instance?.PlaySfxAt(AlchemySfxType.DoorCreak, transform.position, 0.06f, 0.75f);
                    }
                }
            }

            if (_doorCol != null)
            {
                _doorCol.isTrigger = _isOpen;
            }

            float targetAngle = _isOpen ? OpenAngleDegrees : 0.0f;
            float t = 1.0f - Mathf.Exp(-9.5f * Time.deltaTime);
            _currentAngle = Mathf.Lerp(_currentAngle, targetAngle, t);
            Vector3 euler = transform.localEulerAngles;
            transform.localRotation = Quaternion.Euler(euler.x, _closedYaw + _currentAngle, euler.z);
        }
    }
}
