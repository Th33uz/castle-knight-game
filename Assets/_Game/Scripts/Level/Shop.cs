using UnityEngine;

/// <summary>
/// Loja no mundo: o raposo vendedor. Quando o jogador entra na area, mostra o
/// aviso da tecla E flutuando; ao apertar, abre a ShopUI.
/// </summary>
public class Shop : MonoBehaviour
{
    [SerializeField] private SpriteRenderer vendedor;
    [SerializeField] private SpriteRenderer aviso;
    [Tooltip("Keycap mostrado quando o jogador esta no teclado.")]
    [SerializeField] private Sprite avisoTeclado;
    [Tooltip("Botao mostrado quando o jogador esta no controle.")]
    [SerializeField] private Sprite avisoControle;
    [Tooltip("O desenho original do vendedor olha para a direita?")]
    [SerializeField] private bool vendedorOlhaParaDireita = true;

    private Transform jogador;
    private PlayerController2D controladorDoJogador;   // quem entrou na area: e ele que abre e compra
    private Vector3 posicaoBaseDoAviso;

    private void Awake()
    {
        if (aviso != null)
        {
            posicaoBaseDoAviso = aviso.transform.localPosition;
            aviso.enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player"))
            return;

        jogador = outro.transform;
        controladorDoJogador = outro.GetComponent<PlayerController2D>();
        if (aviso != null) aviso.enabled = true;
    }

    private void OnTriggerExit2D(Collider2D outro)
    {
        if (!outro.CompareTag("Player") || outro.transform != jogador)
            return;

        jogador = null;
        controladorDoJogador = null;
        if (aviso != null) aviso.enabled = false;
    }

    private void Update()
    {
        if (jogador == null)
            return;

        // O vendedor vira para o jogador.
        if (vendedor != null)
        {
            bool jogadorADireita = jogador.position.x > transform.position.x;
            vendedor.flipX = vendedorOlhaParaDireita ? !jogadorADireita : jogadorADireita;
        }

        if (aviso != null)
        {
            aviso.transform.localPosition = posicaoBaseDoAviso + Vector3.up * Mathf.Sin(Time.time * 3f) * 0.12f;

            // Mostra a tecla ou o botao do controle, conforme o que o jogador usa.
            Sprite certo = GameInput.UsandoControle ? avisoControle : avisoTeclado;
            if (certo != null && aviso.sprite != certo)
                aviso.sprite = certo;
        }

        int numero = controladorDoJogador != null ? controladorDoJogador.NumeroDoJogador : 1;
        if (!ShopUI.Aberta && GameInput.InteragiuAgoraDe(numero))
            ShopUI.Abrir(controladorDoJogador);
    }

    /// <summary>E no teclado, Y no controle, de qualquer jogador (fecha a loja).</summary>
    public static bool ApertouInteragir() => GameInput.InteragiuAgoraQualquer;
}
