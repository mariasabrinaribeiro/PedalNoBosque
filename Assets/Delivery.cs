using UnityEngine;

public class Delivery : MonoBehaviour
{
    [SerializeField] float delay = 0.2f;
    private DriverPro driver;

    void Start()
    {
        driver = GetComponent<DriverPro>();
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        HandleCollision(collision);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        HandleCollision(collision.collider);
    }

    private void HandleCollision(Collider2D collision)
    {
        GameUIController ui = GameUIController.Instance;
        bool routeActive = ui != null && ui.HasDeliveryRoute;
        if (collision.CompareTag("package"))
        {
            if (driver != null)
            {
                if (driver.cargo < driver.maxCargo)
                {
                    driver.cargo++;
                    driver.score += 250000; // 250k pontos ao pegar o sorvete!
                    Debug.Log("Picked up package. Cargo: " + driver.cargo);

                    ParticleSystem ps = GetComponent<ParticleSystem>();
                    if (ps != null) ps.Play();

                    if (ui != null)
                    {
                        ui.TriggerActionFeedback(false);
                    }
                    else if (GameAudioController.Instance != null)
                    {
                        GameAudioController.Instance.PlayHit();
                    }

                    if (routeActive)
                    {
                        collision.gameObject.SetActive(false);
                        ui.ShowRoutePickup(driver.cargo);
                    }

                    Destroy(collision.gameObject, delay);
                }
                else
                {
                    if (ui != null)
                    {
                        ui.ShowWarning(routeActive ? "CARGA CHEIA! SIGA A SETA PARA ENTREGAR." : "CARGA CHEIA! VÁ ATÉ A ÁREA DE DESCARGA!");
                    }
                }
            }
        }
        else if (routeActive ? driver != null && ui.CanUnloadAtRouteStop(collision, driver.cargo) : IsDeliveryPoint(collision))
        {
            if (driver != null && driver.cargo > 0)
            {
                int itemsDelivered = driver.cargo;
                driver.score += itemsDelivered * 1000000; // 1 milhão de pontos por sorvete entregue!
                driver.cargo = 0;

                Debug.Log("Delivered " + itemsDelivered + " packages. Score: " + driver.score);

                // Play delivery particles
                ParticleSystem ps = GetComponent<ParticleSystem>();
                if (ps != null) ps.Play();

                // 1. Reward the player with "Girl Power" boost for 7 seconds!
                driver.ActivateGirlPower(7f);

                // 2. Notify MissionManager of delivery progress
                if (MissionManager.Instance != null)
                {
                    MissionManager.Instance.OnIceCreamDelivered();
                }

                if (ui != null)
                {
                    ui.TriggerActionFeedback(true);
                }

                // Show delivery message in HUD
                if (routeActive)
                {
                    ui.CompleteRouteStop(itemsDelivered);
                }
                else if (ui != null)
                {
                    ui.ShowDeliveryMessage("ENTREGUE! GIRL POWER ATIVADO! +" + (itemsDelivered * 1000000).ToString("N0") + " PONTOS");
                }
            }
        }
    }

    private bool IsDeliveryPoint(Collider2D collision)
    {
        if (collision.CompareTag("Customer") || collision.CompareTag("Pink House"))
            return true;

        Transform current = collision.transform;
        while (current != null)
        {
            string nameLower = current.name.ToLower();
            if (nameLower.Contains("descarga") || nameLower.Contains("tapete"))
            {
                return true;
            }
            current = current.parent;
        }

        return false;
    }
}
