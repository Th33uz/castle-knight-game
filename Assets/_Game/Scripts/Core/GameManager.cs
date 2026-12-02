using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Guarda o estado global do jogo (vidas, moedas, checkpoint atual) e cuida da
/// troca de fases. Existe uma unica instancia, que sobrevive ao carregar cenas.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Configuracao")]
    [SerializeField] private int vidasIniciais = 3;
    [SerializeField] private string cenaMenu = "MainMenu";
    [Tooltip("Cutscene que toca ao clicar em JOGAR; ela carrega o tutorial no fim.")]
    [SerializeField] private string cenaCutscene = "Cutscene";
    [Tooltip("Para onde a cutscene leva. Terminar o tutorial volta ao menu (ele nao esta na ordem abaixo).")]
    [SerializeField] private string cenaTutorial = "Tutorial";
    [Tooltip("Ordem das fases de verdade. ProximaFase() anda por esta lista, por nome; quem nao esta nela volta ao menu.")]
    [SerializeField] private string[] ordemDasFases = { "Fase1", "Fase2", "Fase3", "Fase4" };
    [Tooltip("Cutscene que toca ao terminar a ultima fase da lista; ela volta ao menu no fim. Vazio = volta direto ao menu.")]
    [SerializeField] private string cenaCutsceneFinal = "CutsceneFinal";
    [Tooltip("Segundos entre a morte e o reinicio da fase: da tempo da animacao e do fade.")]
    [SerializeField] private float atrasoParaReiniciar = 1.4f;

    public int Vidas { get; private set; }
    public int Moedas { get; private set; }

    /// <summary>Coracoes comprados na loja; somam a vida maxima do jogador ate o fim da partida.</summary>
    public int CoracoesExtras { get; private set; }
    public const int MaximoDeCoracoesExtras = 2; // 3 base + 2 = 5 coracoes

    /// <summary>Devolve o GameManager, criando um se a cena foi aberta direto no Editor.</summary>
    public static GameManager Garantir()
    {
        if (Instance != null)
            return Instance;

        GameObject go = new GameObject("GameManager (criado automaticamente)");
        return go.AddComponent<GameManager>();
    }

    // Posicao do ultimo checkpoint tocado, para o jogador reaparecer nela.
    private Vector3 posicaoCheckpoint;
    private bool temCheckpoint;
    private string cenaDoCheckpoint;

    /// <summary>Disparado sempre que vidas ou moedas mudam, para a HUD se atualizar.</summary>
    public event System.Action OnEstadoMudou;

    private void Awake()
    {
        // Padrao singleton: se ja existe um GameManager, este aqui e duplicado.
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Vidas = vidasIniciais;

        // Audio e fade vivem no mesmo objeto persistente.
        if (GetComponent<AudioManager>() == null) gameObject.AddComponent<AudioManager>();
        if (GetComponent<ScreenFader>() == null) gameObject.AddComponent<ScreenFader>();
    }

    // ----------------- Vidas e moedas -----------------

    [Tooltip("A cada tantas moedas o jogador ganha uma tentativa extra. 0 desliga.")]
    [SerializeField] private int moedasPorVidaExtra = 50;

    public void AdicionarMoeda(int quantidade = 1)
    {
        int antes = Moedas;
        Moedas += quantidade;

        // Cruzou um multiplo de 50: tentativa extra, como nas moedas do Mario.
        if (moedasPorVidaExtra > 0 && Moedas / moedasPorVidaExtra > antes / moedasPorVidaExtra)
        {
            Vidas++;
            AudioManager.Sfx(RetroSfx.VidaExtra);
        }

        OnEstadoMudou?.Invoke();
    }

    /// <summary>Tenta gastar moedas na loja. Devolve false se nao tem saldo.</summary>
    public bool GastarMoedas(int quantidade)
    {
        if (Moedas < quantidade)
            return false;

        Moedas -= quantidade;
        OnEstadoMudou?.Invoke();
        return true;
    }

    public void AdicionarVida(int quantidade = 1)
    {
        Vidas += quantidade;
        OnEstadoMudou?.Invoke();
    }

    public bool AdicionarCoracaoExtra()
    {
        if (CoracoesExtras >= MaximoDeCoracoesExtras)
            return false;

        CoracoesExtras++;
        OnEstadoMudou?.Invoke();
        return true;
    }

    /// <summary>Tira uma vida. Reinicia a fase, ou volta ao menu se acabaram as vidas.</summary>
    public void PerderVida()
    {
        Vidas--;
        OnEstadoMudou?.Invoke();

        if (Vidas > 0)
            Invoke(nameof(ReiniciarFase), atrasoParaReiniciar);
        else
            Invoke(nameof(GameOver), atrasoParaReiniciar);
    }

    // ----------------- Checkpoints -----------------

    public void SalvarCheckpoint(Vector3 posicao)
    {
        posicaoCheckpoint = posicao;
        temCheckpoint = true;
        cenaDoCheckpoint = SceneManager.GetActiveScene().name;
    }

    /// <summary>
    /// Devolve o ponto onde o jogador deve nascer nesta cena.
    /// Se nao houver checkpoint valido, devolve <paramref name="padrao"/>.
    /// </summary>
    public Vector3 PontoDeNascimento(Vector3 padrao)
    {
        bool checkpointEhDestaCena = temCheckpoint && cenaDoCheckpoint == SceneManager.GetActiveScene().name;
        return checkpointEhDestaCena ? posicaoCheckpoint : padrao;
    }

    private void LimparCheckpoint()
    {
        temCheckpoint = false;
        cenaDoCheckpoint = null;
        itensColetados.Clear();
    }

    // ----------------- Itens ja pegos -----------------
    // Morrer recarrega a cena inteira, entao toda gema e fruta renasceria e o
    // jogador poderia pegar as mesmas de novo a cada vida. Cada item pego fica
    // anotado por cena + posicao; ao renascer, o Collectible se apaga sozinho
    // se ja estiver na lista. A lista zera junto com o checkpoint (fase nova,
    // menu, partida nova).

    private readonly System.Collections.Generic.HashSet<string> itensColetados = new System.Collections.Generic.HashSet<string>();

    private static string ChaveDoItem(Vector3 posicao)
    {
        return SceneManager.GetActiveScene().name + ":" + posicao.x.ToString("F1") + ":" + posicao.y.ToString("F1");
    }

    public void RegistrarItemColetado(Vector3 posicao) => itensColetados.Add(ChaveDoItem(posicao));

    public bool ItemJaColetado(Vector3 posicao) => itensColetados.Contains(ChaveDoItem(posicao));

    // ----------------- Troca de cenas -----------------

    public void ReiniciarFase()
    {
        CarregarCena(SceneManager.GetActiveScene().name, limparCheckpoint: false);
    }

    /// <summary>
    /// Vai para a proxima fase da lista. Depois da ultima, toca a cutscene final
    /// (que volta ao menu). Quem nao esta na lista (tutorial) volta direto ao menu.
    ///
    /// A busca e por NOME, e nao pelo indice do Build Settings: assim adicionar
    /// uma cena que nao e fase (cutscene, creditos) nao quebra a progressao.
    /// </summary>
    public void ProximaFase()
    {
        string atual = SceneManager.GetActiveScene().name;
        int indice = System.Array.IndexOf(ordemDasFases, atual);

        // O tutorial e o comeco da partida: terminou, segue para a Fase 1.
        if (atual == cenaTutorial && ordemDasFases.Length > 0)
            CarregarCena(ordemDasFases[0], limparCheckpoint: true);
        else if (indice >= 0 && indice + 1 < ordemDasFases.Length)
            CarregarCena(ordemDasFases[indice + 1], limparCheckpoint: true);
        else if (indice == ordemDasFases.Length - 1 && !string.IsNullOrEmpty(cenaCutsceneFinal))
            CarregarCena(cenaCutsceneFinal, limparCheckpoint: true);
        else
            VoltarAoMenu();
    }

    /// <summary>Botao JOGAR: comeca uma partida nova pela cutscene.</summary>
    public void ComecarJogo()
    {
        ReiniciarPartida();
        CarregarCena(cenaCutscene, limparCheckpoint: true);
    }

    /// <summary>Para onde a cutscene vai quando o jogador aceita o tutorial.</summary>
    public string PrimeiraFase => cenaTutorial;

    /// <summary>Primeira fase da lista de verdade: para quem pula o tutorial, e para onde o tutorial leva.</summary>
    public string PrimeiraFaseDeVerdade => ordemDasFases.Length > 0 ? ordemDasFases[0] : cenaMenu;

    /// <summary>
    /// Opcao da tela FASES: entrar na fase ja com a vida maxima (3 + os coracoes
    /// extras da loja). Serve para mostrar o jogo sem precisar farmar diamantes.
    /// Nao vale para JOGAR, que e a partida de verdade.
    /// </summary>
    public bool ComecarComCoracoesNoMaximo { get; set; }

    /// <summary>
    /// 1 ou 2. Com 2, o LevelManager faz nascer um segundo heroi (azulado), o
    /// jogador 1 fica no teclado e o 2 no controle, e a camera enquadra os dois.
    /// Tentativas, diamantes e coracoes extras sao compartilhados.
    /// </summary>
    public int Jogadores
    {
        get => RedeOnline.Ativa ? 2 : jogadores;   // online e sempre uma dupla
        set => jogadores = value;
    }

    private int jogadores = 1;

    /// <summary>Botao COMECAR da tela ONLINE (so o dono da sala): partida nova direto na Fase 1, para os dois.</summary>
    public void ComecarOnline()
    {
        ReiniciarPartida();
        CarregarCena(PrimeiraFaseDeVerdade, limparCheckpoint: true);
    }

    /// <summary>
    /// Morte no modo de dois jogadores. Custa uma tentativa, como sempre; mas se
    /// o parceiro esta vivo, quem morreu reaparece do lado dele em 2 s, em vez
    /// de a fase inteira recomecar. So com os dois caidos a fase reinicia.
    /// </summary>
    public void PerderVidaCoop(PlayerHealth quemMorreu)
    {
        // Online as tentativas nao acabam: cada um tem o seu contador e eles
        // nunca bateriam; morrer so custa esperar o parceiro.
        if (!RedeOnline.Ativa)
        {
            Vidas--;
            OnEstadoMudou?.Invoke();
        }

        if (Vidas <= 0)
        {
            ScreenFader.Escurecer(0.6f);
            Invoke(nameof(GameOver), atrasoParaReiniciar);
            return;
        }

        PlayerHealth parceiro = ParceiroVivo(quemMorreu);
        if (parceiro != null)
        {
            StartCoroutine(ReviverPerto(quemMorreu, parceiro));
            return;
        }

        ScreenFader.Escurecer(0.6f);
        Invoke(nameof(ReiniciarFase), atrasoParaReiniciar);
    }

    private static PlayerHealth ParceiroVivo(PlayerHealth quem)
    {
        // Online: o fantasma do parceiro tem a vida espelhada pela rede.
        if (RedeOnline.Ativa)
        {
            Transform parceiro = RedeOnline.ParceiroVivo();
            return parceiro != null ? parceiro.GetComponent<PlayerHealth>() : null;
        }

        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
        {
            PlayerHealth vida = go.GetComponent<PlayerHealth>();
            if (vida != null && vida != quem && !vida.Morto)
                return vida;
        }

        return null;
    }

    private System.Collections.IEnumerator ReviverPerto(PlayerHealth quem, PlayerHealth parceiro)
    {
        yield return new WaitForSeconds(2f);

        if (quem == null)
            yield break;

        // O parceiro pode ter morrido nesse meio tempo: ai nao ha onde reaparecer.
        PlayerHealth alvo = parceiro != null && !parceiro.Morto ? parceiro : ParceiroVivo(quem);
        if (alvo == null)
        {
            ReiniciarFase();
            yield break;
        }

        quem.Reviver(alvo.transform.position + Vector3.up * 1.5f);
    }

    /// <summary>Comeca um jogo novo direto numa fase (menu de selecao de fases).</summary>
    public void IrParaFase(string cena)
    {
        ReiniciarPartida();

        if (ComecarComCoracoesNoMaximo)
        {
            CoracoesExtras = MaximoDeCoracoesExtras;
            OnEstadoMudou?.Invoke();
        }

        CarregarCena(cena, limparCheckpoint: true);
    }

    public void VoltarAoMenu()
    {
        ReiniciarPartida();
        CarregarCena(cenaMenu, limparCheckpoint: true);
    }

    private void ReiniciarPartida()
    {
        Vidas = vidasIniciais;
        Moedas = 0;
        CoracoesExtras = 0;
        OnEstadoMudou?.Invoke();
    }

    private void GameOver()
    {
        VoltarAoMenu();
    }

    private void CarregarCena(string nome, bool limparCheckpoint)
    {
        if (limparCheckpoint)
            LimparCheckpoint();

        Time.timeScale = 1f; // garante que o jogo nao fique pausado apos o menu de pausa

        // Online so o dono da sala troca de cena; o Photon leva o parceiro junto
        // (AutomaticallySyncScene). O outro lado ignora o pedido.
        if (RedeOnline.Ativa)
        {
            RedeOnline.CarregarCena(nome);
            return;
        }

        SceneManager.LoadScene(nome);
    }

    public void SairDoJogo()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
