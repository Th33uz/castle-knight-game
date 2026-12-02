using UnityEngine;

public enum TipoDeItem
{
    Moeda,  // diamante: soma no contador
    Cura    // fruta: recupera vida; so pode ser pega se o jogador estiver machucado
}

/// <summary>
/// Item que o jogador pega ao encostar. O colisor precisa estar marcado como
/// "Is Trigger".
/// </summary>
public class Collectible : MonoBehaviour
{
    [SerializeField] private TipoDeItem tipo = TipoDeItem.Moeda;
    [Tooltip("Moeda: quantas moedas vale. Cura: quantos pontos de vida recupera.")]
    [SerializeField] private int valor = 1;
    [SerializeField] private AudioClip somAoPegar;
    [Tooltip("Efeito opcional que aparece no lugar do item ao pega-lo.")]
    [SerializeField] private GameObject efeitoVisual;

    private bool jaPego;

    private void Start()
    {
        // Renasceu no checkpoint: o que ja foi pego nesta fase nao volta.
        if (GameManager.Instance != null && GameManager.Instance.ItemJaColetado(transform.position))
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        // A trava evita contar duas vezes se o jogador tiver mais de um colisor.
        // Online, o fantasma do parceiro nao pega nada aqui: quem pegou avisa por RPC.
        if (jaPego || !outro.CompareTag("Player") || !RedeOnline.EhDono(outro))
            return;

        if (tipo == TipoDeItem.Cura)
        {
            PlayerHealth vida = outro.GetComponent<PlayerHealth>();

            // Com a vida cheia a fruta fica no lugar, esperando ser util.
            if (vida == null || vida.VidaAtual >= vida.VidaMaxima)
                return;

            vida.Curar(valor);
            AudioManager.Sfx(somAoPegar != null ? somAoPegar : RetroSfx.Cura);
        }
        else
        {
            if (GameManager.Instance != null)
                GameManager.Instance.AdicionarMoeda(valor);

            AudioManager.Sfx(somAoPegar != null ? somAoPegar : RetroSfx.Moeda);
        }

        RedeOnline.AvisarOutros("ItemColetadoRPC", transform.position);
        Sumir();
    }

    private void Sumir()
    {
        jaPego = true;

        if (GameManager.Instance != null)
            GameManager.Instance.RegistrarItemColetado(transform.position);

        if (efeitoVisual != null)
            Instantiate(efeitoVisual, transform.position, Quaternion.identity);

        Destroy(gameObject);
    }

    /// <summary>
    /// Online: o parceiro pegou o item que esta nesta posicao. Some aqui tambem;
    /// diamantes contam para os dois (a dupla divide o mesmo saldo), a fruta
    /// curou so quem pegou.
    /// </summary>
    public static void ColetarRemoto(Vector3 posicao)
    {
        foreach (Collectible item in FindObjectsByType<Collectible>(FindObjectsSortMode.None))
        {
            if (item.jaPego || (item.transform.position - posicao).sqrMagnitude > 0.01f)
                continue;

            if (item.tipo == TipoDeItem.Moeda && GameManager.Instance != null)
                GameManager.Instance.AdicionarMoeda(item.valor);

            item.Sumir();
            return;
        }
    }
}
