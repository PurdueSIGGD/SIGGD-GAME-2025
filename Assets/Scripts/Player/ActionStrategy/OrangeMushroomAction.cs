using UnityEngine;
using System.Collections;

public class OrangeMushroomItemAction : IPlayerActionStrategy
{
    [SerializeField] private float speedMultiplier = 1.2f;

    private static readonly string eatSound = "PlayerConsume";
    protected override void OnEnter()
    {
        base.OnEnter();
        SIGGD.Achievements.AchievementProgress.RecordMushroomEaten("Orange");
        Inventory.Instance.Decrement();
        AudioManager.Instance.PlayOneShotNoAsync(eatSound, PlayerID.Instance.gameObject.transform.position);
        GameObject player = PlayerID.Instance.gameObject;
        player.GetComponent<MonoBehaviour>().StartCoroutine(SpeedUp(player));
        PlayerID.Instance.GetComponent<PlayerHunger>().UpdateHunger(5);
        Debug.Log("player ate an orange mushroom");
    }

    private IEnumerator SpeedUp(GameObject player)
    {
        player.GetComponent<PlayerMovement>().speedMultiplier = speedMultiplier;
        yield return new WaitForSeconds(8);
        player.GetComponent<PlayerMovement>().speedMultiplier = 1f;
    }
}