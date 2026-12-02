using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tela JOGAR ONLINE: duas vagas lado a lado (voce e o parceiro), o estado da
/// conexao com cor e icone, e uma frase dizendo o que fazer agora. Antes era um
/// texto tecnico solto ("Na sala (1/2)"), e nao dava para saber se faltava o
/// parceiro, a conexao ou apertar algum botao.
///
/// Le tudo da RedeOnline a cada quadro; nao guarda estado proprio.
/// </summary>
public class TelaOnline : MonoBehaviour
{
    [Header("Sua vaga")]
    [SerializeField] private TMP_Text papelLocal;

    [Header("Vaga do parceiro")]
    [SerializeField] private Image heroiDoParceiro;
    [SerializeField] private TMP_Text estadoDoParceiro;

    [Header("Conexao")]
    [SerializeField] private Image iconeDaConexao;
    [SerializeField] private Sprite spriteConectado;
    [SerializeField] private Sprite spriteDesconectado;
    [SerializeField] private TMP_Text textoDaConexao;

    [Header("O que fazer agora")]
    [SerializeField] private TMP_Text instrucao;
    [SerializeField] private Button botaoComecar;

    private static readonly Color Verde = new Color(0.55f, 0.95f, 0.45f);
    private static readonly Color Amarelo = new Color(1f, 0.85f, 0.3f);
    private static readonly Color Vermelho = new Color(1f, 0.48f, 0.42f);
    private static readonly Color Apagado = new Color(0.6f, 0.6f, 0.66f);
    private static readonly Color Branco = new Color(0.96f, 0.94f, 0.88f);

    /// <summary>Mesmo azul do segundo cavaleiro dentro do jogo.</summary>
    private static readonly Color AzulDoParceiro = new Color(0.62f, 0.8f, 1f);

    /// <summary>Silhueta da vaga vazia.</summary>
    private static readonly Color VagaVazia = new Color(0f, 0f, 0f, 0.6f);

    /// <summary>So o dono da sala, e so com os dois dentro: comecar sozinho deixaria o parceiro de fora.</summary>
    public static bool PodeComecar => RedeOnline.Ativa && RedeOnline.EhMestre && RedeOnline.JogadoresNaSala >= 2;

    private void Update()
    {
        bool naSala = RedeOnline.Ativa;
        bool dupla = naSala && RedeOnline.JogadoresNaSala >= 2;
        string pontos = new string('.', 1 + (int)(Time.unscaledTime * 2f) % 3);

        // ----- Conexao -----
        if (naSala)
            MostrarConexao(true, "CONECTADO", Verde, piscar: false);
        else if (RedeOnline.Tentando)
            MostrarConexao(true, "CONECTANDO" + pontos, Amarelo, piscar: true);
        else
            MostrarConexao(false, "SEM CONEXÃO", Vermelho, piscar: false);

        // ----- Vagas -----
        if (papelLocal != null)
            papelLocal.text = !naSala ? "" : RedeOnline.EhMestre ? "DONO DA SALA" : "CONVIDADO";

        if (heroiDoParceiro != null)
            heroiDoParceiro.color = dupla ? AzulDoParceiro : VagaVazia;

        if (estadoDoParceiro != null)
        {
            estadoDoParceiro.text = dupla ? "CONECTADO" : naSala ? "ESPERANDO" + pontos : "";
            estadoDoParceiro.color = dupla ? Verde : Apagado;
        }

        // ----- O que fazer -----
        if (instrucao != null)
        {
            if (dupla)
            {
                instrucao.text = RedeOnline.EhMestre
                    ? "TUDO PRONTO! APERTE COMEÇAR."
                    : "TUDO PRONTO! AGORA O DONO DA SALA APERTA COMEÇAR.";
                instrucao.color = Verde;
            }
            else if (naSala)
            {
                instrucao.text = "SALA ABERTA! PEÇA PARA O PARCEIRO ABRIR O JOGO E APERTAR ONLINE.";
                instrucao.color = Branco;
            }
            else if (RedeOnline.Tentando)
            {
                instrucao.text = "PROCURANDO UMA SALA. SE NINGUÉM ESTIVER ESPERANDO, VOCÊ ABRE UMA.";
                instrucao.color = Branco;
            }
            else
            {
                // Sem conexao: o motivo vem da RedeOnline (queda, servidor cheio...).
                instrucao.text = RedeOnline.Status.ToUpperInvariant();
                instrucao.color = Vermelho;
            }
        }

        if (botaoComecar != null)
            botaoComecar.interactable = PodeComecar;
    }

    private void MostrarConexao(bool conectado, string texto, Color cor, bool piscar)
    {
        if (iconeDaConexao != null)
        {
            iconeDaConexao.sprite = conectado ? spriteConectado : spriteDesconectado;
            float alfa = piscar ? 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f)) : 1f;
            iconeDaConexao.color = new Color(cor.r, cor.g, cor.b, alfa);
        }

        if (textoDaConexao != null)
        {
            textoDaConexao.text = texto;
            textoDaConexao.color = cor;
        }
    }
}
