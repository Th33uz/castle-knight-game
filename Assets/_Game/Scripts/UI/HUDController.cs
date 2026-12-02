using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mostra na tela a vida, os diamantes e as tentativas.
///
/// A vida pode ser exibida de duas formas: como fileira de coracoes, se o
/// array de imagens estiver preenchido, ou como texto, caso contrario.
/// A HUD se atualiza por eventos, sem checar nada no Update; quando um numero
/// muda, ele da um pulo rapido, para o jogador perceber o que aconteceu.
/// </summary>
public class HUDController : MonoBehaviour
{
    [Header("Vida em coracoes (opcional)")]
    [Tooltip("Uma Image por ponto de vida, na ordem da esquerda para a direita.")]
    [SerializeField] private Image[] imagensCoracoes;
    [SerializeField] private Sprite coracaoCheio;
    [SerializeField] private Sprite coracaoVazio;

    [Header("Segundo jogador (opcional)")]
    [Tooltip("Coracoes do jogador 2, no canto direito. So aparecem no modo de dois jogadores.")]
    [SerializeField] private Image[] imagensCoracoesJogador2;
    [SerializeField] private GameObject grupoJogador2;
    [Tooltip("Texto abaixo dos coracoes do jogador 2: 'JOGADOR 2 (CONTROLE)' no local, 'PARCEIRO (ONLINE)' no online.")]
    [SerializeField] private TMP_Text rotuloJogador2;

    [Header("Textos")]
    [SerializeField] private TMP_Text textoVida;
    [SerializeField] private TMP_Text textoMoedas;
    [SerializeField] private TMP_Text textoTentativas;

    private PlayerHealth vidaDoJogador;
    private PlayerHealth vidaDoJogador2;

    // Ultimos valores mostrados: so pulsa o que mudou de verdade.
    private int moedasMostradas = -1;
    private int tentativasMostradas = -1;
    private int vidaMostrada = -1;
    private int vidaMostrada2 = -1;

    private void Start()
    {
        ConectarNosJogadores();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnEstadoMudou += AtualizarContadores;
            AtualizarContadores();
        }
    }

    private void OnDestroy()
    {
        // Sempre desinscrever: o GameManager sobrevive a troca de cena e
        // continuaria chamando uma HUD que ja foi destruida.
        if (GameManager.Instance != null)
            GameManager.Instance.OnEstadoMudou -= AtualizarContadores;

        if (vidaDoJogador != null)
            vidaDoJogador.OnVidaMudou -= AtualizarVida;
        if (vidaDoJogador2 != null)
            vidaDoJogador2.OnVidaMudou -= AtualizarVida;
    }

    private void Update()
    {
        // O segundo heroi nasce no Start do LevelManager, que pode rodar depois
        // deste: enquanto ele nao aparece, continua procurando.
        bool esperaSegundo = GameManager.Instance != null && GameManager.Instance.Jogadores >= 2;
        if (esperaSegundo && vidaDoJogador2 == null && Time.frameCount % 10 == 0)
            ConectarNosJogadores();
    }

    private void ConectarNosJogadores()
    {
        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
        {
            PlayerHealth vida = go.GetComponent<PlayerHealth>();
            PlayerController2D controlador = go.GetComponent<PlayerController2D>();
            if (vida == null)
                continue;

            bool segundo = controlador != null && controlador.NumeroDoJogador == 2;

            if (segundo && vidaDoJogador2 == null)
            {
                vidaDoJogador2 = vida;
                vida.OnVidaMudou += AtualizarVida;
            }
            else if (!segundo && vidaDoJogador == null)
            {
                vidaDoJogador = vida;
                vida.OnVidaMudou += AtualizarVida;
            }
        }

        if (grupoJogador2 != null)
            grupoJogador2.SetActive(vidaDoJogador2 != null);

        if (rotuloJogador2 != null)
            rotuloJogador2.text = RedeOnline.Ativa ? "PARCEIRO  (ONLINE)" : "JOGADOR 2  (CONTROLE)";

        AtualizarVida();
    }

    private void AtualizarVida()
    {
        vidaMostrada = DesenharCoracoes(vidaDoJogador, imagensCoracoes, vidaMostrada);
        vidaMostrada2 = DesenharCoracoes(vidaDoJogador2, imagensCoracoesJogador2, vidaMostrada2);

        if (textoVida != null && vidaDoJogador != null)
            textoVida.text = vidaDoJogador.VidaAtual + "/" + vidaDoJogador.VidaMaxima;
    }

    /// <summary>Desenha a fileira e devolve a vida mostrada (para saber o que mudou da proxima vez).</summary>
    private int DesenharCoracoes(PlayerHealth vida, Image[] imagens, int vidaAnterior)
    {
        if (vida == null || imagens == null || imagens.Length == 0)
            return vidaAnterior;

        for (int i = 0; i < imagens.Length; i++)
        {
            if (imagens[i] == null)
                continue;

            // Esconde os coracoes que passam do maximo de vida configurado.
            bool existeEsteCoracao = i < vida.VidaMaxima;
            imagens[i].enabled = existeEsteCoracao;

            if (existeEsteCoracao)
                imagens[i].sprite = i < vida.VidaAtual ? coracaoCheio : coracaoVazio;
        }

        // O coracao que acabou de esvaziar (ou de encher) pula.
        if (vidaAnterior >= 0 && vidaAnterior != vida.VidaAtual)
        {
            int indice = Mathf.Clamp(Mathf.Min(vidaAnterior, vida.VidaAtual), 0, imagens.Length - 1);
            if (vida.VidaAtual > vidaAnterior)
                indice = Mathf.Clamp(vida.VidaAtual - 1, 0, imagens.Length - 1);
            if (imagens[indice] != null)
                StartCoroutine(Pulsar(imagens[indice].rectTransform, 1.45f));
        }

        return vida.VidaAtual;
    }

    private void AtualizarContadores()
    {
        if (GameManager.Instance == null)
            return;

        int moedas = GameManager.Instance.Moedas;
        int tentativas = GameManager.Instance.Vidas;

        if (textoMoedas != null)
        {
            textoMoedas.text = moedas.ToString();
            if (moedasMostradas >= 0 && moedas != moedasMostradas)
                StartCoroutine(Pulsar(textoMoedas.rectTransform, 1.35f));
        }

        if (textoTentativas != null)
        {
            textoTentativas.text = "x" + tentativas;
            if (tentativasMostradas >= 0 && tentativas != tentativasMostradas)
                StartCoroutine(Pulsar(textoTentativas.rectTransform, 1.5f));
        }

        moedasMostradas = moedas;
        tentativasMostradas = tentativas;
    }

    /// <summary>
    /// Cresce e volta ao tamanho normal em 0,25 s. Em tempo real (unscaled):
    /// a loja pausa o jogo e as compras tambem mexem nos contadores.
    /// </summary>
    private static IEnumerator Pulsar(RectTransform alvo, float escala)
    {
        const float duracao = 0.25f;

        for (float t = 0f; t < duracao && alvo != null; t += Time.unscaledDeltaTime)
        {
            float resto = 1f - t / duracao;
            alvo.localScale = Vector3.one * (1f + (escala - 1f) * resto * resto);
            yield return null;
        }

        if (alvo != null)
            alvo.localScale = Vector3.one;
    }
}
