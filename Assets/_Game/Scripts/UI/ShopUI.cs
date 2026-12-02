using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tela da loja. Pausa o jogo enquanto aberta; compra por clique ou teclas 1/2/3.
/// Os itens e precos ficam aqui, num lugar so.
/// </summary>
public class ShopUI : MonoBehaviour
{
    public enum TipoDeItem { Fruta, VidaExtra, CoracaoExtra }

    public struct ItemDaLoja
    {
        public string nome, descricao;
        public int preco;
        public TipoDeItem tipo;
    }

    public static readonly ItemDaLoja[] Itens =
    {
        new ItemDaLoja { nome = "FRUTA",          descricao = "recupera 1 coração",            preco = 15, tipo = TipoDeItem.Fruta },
        new ItemDaLoja { nome = "VIDA EXTRA",     descricao = "+1 tentativa",                  preco = 40, tipo = TipoDeItem.VidaExtra },
        new ItemDaLoja { nome = "CORAÇÃO EXTRA",  descricao = "+1 na vida máxima (até 5)",     preco = 70, tipo = TipoDeItem.CoracaoExtra },
    };

    public static ShopUI Instance { get; private set; }
    public static bool Aberta => Instance != null && Instance.raiz != null && Instance.raiz.activeSelf;

    [SerializeField] private GameObject raiz;
    [SerializeField] private TMP_Text textoSaldo;
    [SerializeField] private Button[] botoesComprar;
    [SerializeField] private TMP_Text[] textosStatus;

    private PlayerHealth vidaDoJogador;
    private PlayerController2D controlador;

    // Frame em que a loja abriu. O Shop e a ShopUI leem a mesma tecla no mesmo
    // frame (GetKeyDown vale o frame inteiro): sem esta trava, o Shop abria e a
    // ShopUI fechava em seguida, e a loja parecia nao abrir.
    private int frameQueAbriu = -1;

    // A mesma trava do outro lado: se a ShopUI fechou neste frame, o Shop ainda
    // ve a tecla apertada e reabriria na hora. Qual dos dois Updates roda
    // primeiro depende da ordem de execucao dos scripts, entao os dois lados
    // precisam se proteger.
    private int frameQueFechou = -1;

    // Dispositivo com que os rotulos foram escritos, para reescreve-los quando
    // o jogador troca de teclado para controle com a loja aberta.
    private bool? dispositivoMostrado;

    private void Awake()
    {
        Instance = this;
        if (raiz != null)
            raiz.SetActive(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <param name="quem">O jogador que entrou na loja (dois jogadores: a fruta cura ELE). Vazio = o primeiro da cena.</param>
    public static void Abrir(PlayerController2D quem = null)
    {
        if (Instance == null || Aberta || Time.frameCount == Instance.frameQueFechou)
            return;

        Instance.AbrirInterno(quem);
    }

    private void AbrirInterno(PlayerController2D quem)
    {
        GameObject jogador = quem != null ? quem.gameObject : GameObject.FindGameObjectWithTag("Player");
        if (jogador != null)
        {
            vidaDoJogador = jogador.GetComponent<PlayerHealth>();
            controlador = jogador.GetComponent<PlayerController2D>();
            if (controlador != null) controlador.DefinirControle(false);
        }

        raiz.SetActive(true);
        frameQueAbriu = Time.frameCount;
        Time.timeScale = RedeOnline.Ativa ? 1f : 0f;   // online o mundo nao para para o parceiro
        AudioManager.Sfx(RetroSfx.Checkpoint, 0.5f);
        Atualizar();
        SelecionarPrimeiroBotao();
    }

    public void Fechar()
    {
        if (!Aberta)
            return;

        raiz.SetActive(false);
        frameQueFechou = Time.frameCount;
        Time.timeScale = 1f;

        // Solta o foco, senao o controle continuaria "dentro" da loja fechada.
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);

        if (controlador != null)
            controlador.DefinirControle(true);
    }

    /// <summary>
    /// Poe o foco num botao compravel. Sem isso o controle abre a loja mas nao
    /// tem em que navegar (o mouse funcionaria, o gamepad nao).
    /// </summary>
    private void SelecionarPrimeiroBotao()
    {
        if (EventSystem.current == null || botoesComprar == null)
            return;

        foreach (Button botao in botoesComprar)
        {
            if (botao != null && botao.interactable)
            {
                EventSystem.current.SetSelectedGameObject(botao.gameObject);
                return;
            }
        }

        // Nenhum item disponivel: foca o primeiro mesmo assim, para o
        // direcional conseguir andar ate o botao de fechar.
        if (botoesComprar.Length > 0 && botoesComprar[0] != null)
            EventSystem.current.SetSelectedGameObject(botoesComprar[0].gameObject);
    }

    private void Update()
    {
        // Ignora o frame da abertura: a tecla que abriu ainda conta como "pressionada".
        if (!Aberta || Time.frameCount == frameQueAbriu)
            return;

        // Pegar o controle com a loja ja aberta tem de trocar os atalhos na hora.
        if (dispositivoMostrado != GameInput.UsandoControle)
            Atualizar();

        if (GameInput.PausouAgora || Shop.ApertouInteragir())
        {
            Fechar();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) Comprar(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Comprar(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Comprar(2);
    }

    /// <summary>Ligado no OnClick de cada botao, com o indice do item.</summary>
    public void Comprar(int indice)
    {
        if (indice < 0 || indice >= Itens.Length || GameManager.Instance == null)
            return;

        ItemDaLoja item = Itens[indice];

        if (!PodeComprar(item, out _))
        {
            AudioManager.Sfx(RetroSfx.Recusado);
            return;
        }

        if (!GameManager.Instance.GastarMoedas(item.preco))
        {
            AudioManager.Sfx(RetroSfx.Recusado);
            return;
        }

        switch (item.tipo)
        {
            case TipoDeItem.Fruta:
                vidaDoJogador.Curar(1);
                AudioManager.Sfx(RetroSfx.Cura);
                break;

            case TipoDeItem.VidaExtra:
                GameManager.Instance.AdicionarVida();
                AudioManager.Sfx(RetroSfx.VidaExtra);
                break;

            case TipoDeItem.CoracaoExtra:
                GameManager.Instance.AdicionarCoracaoExtra();
                vidaDoJogador.AumentarVidaMaxima(1);
                AudioManager.Sfx(RetroSfx.VidaExtra);
                break;
        }

        AudioManager.Sfx(RetroSfx.Compra);
        Atualizar();
    }

    /// <summary>Se nao pode, <paramref name="motivo"/> diz por que (aparece no botao).</summary>
    private bool PodeComprar(ItemDaLoja item, out string motivo)
    {
        motivo = "";

        if (item.tipo == TipoDeItem.Fruta && (vidaDoJogador == null || vidaDoJogador.VidaAtual >= vidaDoJogador.VidaMaxima))
        {
            motivo = "VIDA CHEIA";
            return false;
        }

        if (item.tipo == TipoDeItem.CoracaoExtra && GameManager.Instance.CoracoesExtras >= GameManager.MaximoDeCoracoesExtras)
        {
            motivo = "MÁXIMO";
            return false;
        }

        if (GameManager.Instance.Moedas < item.preco)
        {
            motivo = "FALTAM " + (item.preco - GameManager.Instance.Moedas);
            return false;
        }

        return true;
    }

    private void Atualizar()
    {
        if (GameManager.Instance == null)
            return;

        if (textoSaldo != null)
            textoSaldo.text = GameManager.Instance.Moedas.ToString();

        for (int i = 0; i < Itens.Length; i++)
        {
            bool pode = PodeComprar(Itens[i], out string motivo);

            if (botoesComprar != null && i < botoesComprar.Length && botoesComprar[i] != null)
                botoesComprar[i].interactable = pode;

            // O aviso fica ABAIXO do botao e so aparece quando ha um impedimento.
            // O rotulo do botao nunca muda: escrever o motivo por cima dele
            // sobrepunha os dois textos, porque o botao tem o texto e o brilho
            // atras, e so um era trocado.
            if (textosStatus != null && i < textosStatus.Length && textosStatus[i] != null)
                textosStatus[i].text = pode ? "" : motivo;
        }

        dispositivoMostrado = GameInput.UsandoControle;

        // Comprar pode desativar o botao em que o foco estava (vida cheia,
        // saldo acabou): sem isto o controle ficaria preso num botao morto.
        if (EventSystem.current != null)
        {
            GameObject focado = EventSystem.current.currentSelectedGameObject;
            Button botaoFocado = focado != null ? focado.GetComponent<Button>() : null;

            if (botaoFocado == null || !botaoFocado.interactable)
                SelecionarPrimeiroBotao();
        }
    }
}
