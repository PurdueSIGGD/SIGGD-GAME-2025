using UnityEngine;

public class PlayerItemActionState : StateMachineBehaviour
{
    private PlayerStateMachine playerStateMachine;
    private IPlayerActionStrategy playerActionStrategy;

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateEnter(animator, stateInfo, layerIndex);
        playerStateMachine = PlayerID.Instance.stateMachine;

        if (!playerStateMachine.ConsumeActionPress())
        {
            playerActionStrategy = null;
            playerStateMachine.animator.SetBool(Animator.StringToHash("isPerformingAction"), false);
            return;
        }

        var currentItem = playerStateMachine.GetEquippedItem();

        playerActionStrategy = currentItem != null ? currentItem.playerActionStrategy : null;

        if (playerActionStrategy == null) {
            playerStateMachine.animator.SetBool(Animator.StringToHash("isPerformingAction"), false);
        }

        playerActionStrategy?.Enter();
        if (currentItem != null && currentItem.itemType != ItemInfo.ItemType.Empty)
        {
            PlayerID.Instance.playerHUD.TriggerHUDEvent();
        }
    }

    public override void OnStateUpdate(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateUpdate(animator, stateInfo, layerIndex);

        playerActionStrategy?.Update();
    }

    public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        base.OnStateExit(animator, stateInfo, layerIndex);

        playerActionStrategy?.Exit();
    }
}