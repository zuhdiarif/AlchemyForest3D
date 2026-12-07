using UnityEngine;

namespace AlchemyForest.Gameplay
{
    public sealed class MerchantInteractable : MonoBehaviour, IInteractable
    {
        private static readonly int GreetHash = Animator.StringToHash("Greet");

        public Transform CameraFocusPoint;
        public Animator MerchantAnimator;

        private RuntimeAnimatorController _cachedController;
        private bool _hasGreetParam;
        private bool _isTurningToPlayer;
        private Quaternion _targetTurnRotation;

        public string InteractionPrompt => "[E] Trade with Traveling Merchant";
        public Transform FocusAnchor => CameraFocusPoint;

        private void Awake()
        {
            if (MerchantAnimator == null)
            {
                MerchantAnimator = GetComponentInChildren<Animator>();
            }
        }

        private void Update()
        {
            if (!_isTurningToPlayer)
            {
                return;
            }
            float t = 1.0f - Mathf.Exp(-9.0f * Time.unscaledDeltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, _targetTurnRotation, t);
            if (Quaternion.Angle(transform.rotation, _targetTurnRotation) <= 0.5f)
            {
                transform.rotation = _targetTurnRotation;
                _isTurningToPlayer = false;
            }
        }

        public void Interact(PlayerAlchemistController player)
        {
            if (player == null || player.Hub == null)
            {
                return;
            }
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0.0f;
            if (toPlayer.sqrMagnitude > 0.01f)
            {
                _targetTurnRotation = Quaternion.LookRotation(toPlayer.normalized, Vector3.up);
                _isTurningToPlayer = true;
            }
            TriggerGreetAnimation();
            player.FocusOn(CameraFocusPoint, transform.position + Vector3.up * 0.8f);
            player.Hub.RequestOpenMerchant(transform);
        }

        private void TriggerGreetAnimation()
        {
            if (MerchantAnimator == null)
            {
                MerchantAnimator = GetComponentInChildren<Animator>();
            }
            if (MerchantAnimator == null || !MerchantAnimator.isActiveAndEnabled)
            {
                return;
            }
            RefreshAnimatorParamCache();
            if (_hasGreetParam)
            {
                MerchantAnimator.SetTrigger(GreetHash);
            }
        }

        private void RefreshAnimatorParamCache()
        {
            RuntimeAnimatorController ctrl = MerchantAnimator.runtimeAnimatorController;
            if (ctrl == _cachedController)
            {
                return;
            }
            _cachedController = ctrl;
            _hasGreetParam = false;
            if (ctrl == null)
            {
                return;
            }
            AnimatorControllerParameter[] parameters = MerchantAnimator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == GreetHash && parameters[i].type == AnimatorControllerParameterType.Trigger)
                {
                    _hasGreetParam = true;
                    break;
                }
            }
        }
    }
}
