using System.Collections;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer), typeof(BoxCollider))]
public class Interactable : MonoBehaviour, IInteractable
{
    [SerializeField] string prompt = "Eat apple";
    [SerializeField] SurvivalStats.Meter meter = SurvivalStats.Meter.Hunger;
    [SerializeField, Min(0)] float amount = 20;
    [SerializeField] bool singleUse;
    [SerializeField, Min(0)] float respawnDelay = 1.5f;
    [SerializeField] AudioClip consumeSound;
    Supply Item => meter == SurvivalStats.Meter.Thirst ? Supply.Water : Supply.Healthy;
    public string Prompt => !singleUse ? prompt : Item == Supply.Water ? "Take water" : "Take apple";

    MeshRenderer visual;
    BoxCollider pickup;

    void Awake()
    {
        visual = GetComponent<MeshRenderer>();
        pickup = GetComponent<BoxCollider>();
    }

    HomeChange PickupId => meter == SurvivalStats.Meter.Thirst
        ? HomeChange.WaterTaken : HomeChange.MealTaken;

    void Start()
    {
        if (singleUse && GameSession.Current && GameSession.Current.Run.Home.Changed(PickupId))
            gameObject.SetActive(false);
    }

    public void Interact(SurvivalStats user)
    {
        if (!pickup.enabled) return;
        user.TryGetComponent<PlayerSounds>(out var sounds);
        if (singleUse && GameSession.Current && GameSession.Current.Campaign)
        {
            if (GameSession.Current.Run.Home.CollectStarter(Item) && sounds)
                sounds.Pickup(Item);
            gameObject.SetActive(false);
            return;
        }

        user.Restore(meter, amount);
        if (sounds) sounds.Play(consumeSound);
        if (singleUse) gameObject.SetActive(false);
        else StartCoroutine(Respawn());
    }

    IEnumerator Respawn()
    {
        // Keep the host active so its timer can finish.
        pickup.enabled = visual.enabled = false;
        yield return new WaitForSeconds(respawnDelay);
        pickup.enabled = visual.enabled = true;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        if (pickup && visual) pickup.enabled = visual.enabled = true;
    }
}
