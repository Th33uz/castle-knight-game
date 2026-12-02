using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Botoes do menu principal. Os metodos sao ligados no OnClick de cada botao
/// pelo gerador (UIBuilder).
///
/// Fluxo: JOGAR abre a escolha de modo (1 JOGADOR, 2 JOGADORES no mesmo PC ou
/// ONLINE). Antes o menu tinha JOGAR, um botao "1 JOGADOR" que so alternava um
/// numero e um ONLINE solto, e nao dava para entender como os tres se
/// combinavam.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    [Header("Paineis")]
    [SerializeField] private GameObject painelPrincipal;
    [SerializeField] private GameObject painelModo;
    [SerializeField] private GameObject painelControles;
    [SerializeField] private GameObject painelCreditos;
    [SerializeField] private GameObject painelFases;
    [SerializeField] private GameObject painelOnline;

    [Header("Tela FASES")]
    [Tooltip("Botao que alterna entrar na fase com a vida normal ou ja com todos os coracoes.")]
    [SerializeField] private Button botaoCoracoes;
    [Tooltip("Botao que alterna 1 / 2 jogadores (teclado + controle) para quem entra pela selecao de fases.")]
    [SerializeField] private Button botaoJogadores;

    [Header("Some quando nao se aplica")]
    [Tooltip("Some no navegador: numa pagina web o Application.Quit nao faz nada.")]
    [SerializeField] private Button botaoSair;
    [Tooltip("Cartao ONLINE da escolha de modo. Some quando o Photon nao esta instalado.")]
    [SerializeField] private Button cartaoOnline;

    // ----------------- Escolha de modo -----------------

    /// <summary>Botao JOGAR: abre "COMO VOCE QUER JOGAR?".</summary>
    public void MostrarModos() => Mostrar(painelModo);

    /// <summary>Cartao 1 JOGADOR: partida nova, sozinho.</summary>
    public void JogarSozinho()
    {
        GameManager.Garantir().Jogadores = 1;
        GameManager.Instance.ComecarJogo();
    }

    /// <summary>Cartao 2 JOGADORES: partida nova no mesmo PC (um no teclado, outro no controle).</summary>
    public void JogarEmDois()
    {
        GameManager.Garantir().Jogadores = 2;
        GameManager.Instance.ComecarJogo();
    }

    // ----------------- Online -----------------

    /// <summary>Cartao ONLINE: abre a tela e ja entra numa sala (conecta, acha ou cria).</summary>
    public void MostrarOnline()
    {
        Mostrar(painelOnline);
        RedeOnline.EntrarNumaSala();
    }

    /// <summary>COMECAR (dono da sala, com o parceiro dentro): partida nova na Fase 1 para os dois.</summary>
    public void ComecarOnline()
    {
        if (!TelaOnline.PodeComecar)
            return;

        GameManager.Instance.ComecarOnline();
    }

    /// <summary>VOLTAR da tela online: sai da sala e volta para a escolha de modo.</summary>
    public void SairDoOnline()
    {
        RedeOnline.Sair();
        MostrarModos();
    }

    /// <summary>
    /// A conexao caiu no meio da fase e o jogo voltou ao menu: abre a tela online
    /// so com o aviso (sem reconectar sozinho, para nao cair numa sala qualquer).
    /// </summary>
    private void MostrarQuedaDoOnline()
    {
        Mostrar(painelOnline);
    }

    // ----------------- Opcoes da tela FASES -----------------

    /// <summary>Alterna 1 / 2 jogadores na selecao de fases.</summary>
    public void AlternarJogadores()
    {
        GameManager gm = GameManager.Garantir();
        gm.Jogadores = gm.Jogadores >= 2 ? 1 : 2;
        AtualizarRotuloDosJogadores();
    }

    private void AtualizarRotuloDosJogadores()
    {
        bool dois = GameManager.Instance != null && GameManager.Instance.Jogadores >= 2;
        TrocarRotulo(botaoJogadores, dois ? "JOGADORES: 2" : "JOGADORES: 1");
    }

    /// <summary>Alterna a opcao de comecar a fase com a vida maxima e atualiza o rotulo do botao.</summary>
    public void AlternarCoracoesNoMaximo()
    {
        GameManager gm = GameManager.Garantir();
        gm.ComecarComCoracoesNoMaximo = !gm.ComecarComCoracoesNoMaximo;
        AtualizarRotuloDosCoracoes();
    }

    private void AtualizarRotuloDosCoracoes()
    {
        bool maximo = GameManager.Instance != null && GameManager.Instance.ComecarComCoracoesNoMaximo;
        int total = 3 + GameManager.MaximoDeCoracoesExtras;
        TrocarRotulo(botaoCoracoes, maximo ? "CORAÇÕES: MÁXIMO (" + total + ")" : "CORAÇÕES: NORMAL (3)");
    }

    /// <summary>O botao tem dois textos (o rotulo e o brilho por baixo): os dois mudam.</summary>
    private static void TrocarRotulo(Button botao, string rotulo)
    {
        if (botao == null)
            return;

        foreach (TMP_Text texto in botao.GetComponentsInChildren<TMP_Text>(true))
            texto.text = rotulo;
    }

    // ----------------- Ciclo de vida -----------------

    private void Start()
    {
        // O menu tambem precisa de um GameManager, porque e dele que sai o
        // comando para carregar a primeira fase.
        if (GameManager.Instance == null)
        {
            GameObject go = new GameObject("GameManager (criado automaticamente)");
            go.AddComponent<GameManager>();
        }

        AtualizarRotuloDosCoracoes();
        AtualizarRotuloDosJogadores();

        if (Application.platform == RuntimePlatform.WebGLPlayer)
            Esconder(botaoSair);

        if (!RedeOnline.Disponivel)
            Esconder(cartaoOnline);

        // Voltou ao menu ainda na sala (fim do jogo online): fica na tela online,
        // para o dono poder comecar de novo sem reconectar.
        if (RedeOnline.Ativa)
            MostrarOnline();
        else if (RedeOnline.ConsumirQuedaNaPartida())
            MostrarQuedaDoOnline();
        else
            MostrarPrincipal();
    }

    // ----------------- Navegacao entre telas -----------------

    public void MostrarControles() => Mostrar(painelControles);
    public void MostrarCreditos() => Mostrar(painelCreditos);
    public void MostrarFases() => Mostrar(painelFases);
    public void MostrarPrincipal() => Mostrar(painelPrincipal);

    /// <summary>Ligado nos botoes da selecao de fases, com o nome da cena como argumento.</summary>
    public void IrParaFase(string cena)
    {
        GameManager.Instance.IrParaFase(cena);
    }

    public void Sair()
    {
        GameManager.Instance.SairDoJogo();
    }

    private void Mostrar(GameObject painel)
    {
        foreach (GameObject p in new[] { painelPrincipal, painelModo, painelControles, painelCreditos, painelFases, painelOnline })
            if (p != null)
                p.SetActive(p == painel);

        FocarPrimeiroBotao(painel);
    }

    /// <summary>
    /// Poe o foco no primeiro botao do painel que abriu. Sem isso o controle
    /// fica sem nada selecionado ao trocar de tela e para de navegar.
    /// </summary>
    private static void FocarPrimeiroBotao(GameObject painel)
    {
        if (painel == null || EventSystem.current == null)
            return;

        Button primeiro = painel.GetComponentInChildren<Button>();
        EventSystem.current.SetSelectedGameObject(primeiro != null ? primeiro.gameObject : null);
    }

    /// <summary>
    /// Tira um botao da tela e costura a navegacao do controle por cima do
    /// buraco: quem apontava para ele passa a apontar para onde ele apontava.
    /// Sem isso, chegar naquele ponto travaria, porque o Unity nao navega para
    /// um objeto desligado.
    ///
    /// Usado para o SAIR no navegador (la o Application.Quit nao faz nada) e
    /// para o cartao ONLINE quando o Photon nao esta instalado.
    /// </summary>
    private static void Esconder(Button alvo)
    {
        if (alvo == null || !alvo.gameObject.activeSelf || alvo.transform.parent == null)
            return;

        Navigation doAlvo = alvo.navigation;

        foreach (Button b in alvo.transform.parent.GetComponentsInChildren<Button>(true))
        {
            Navigation n = b.navigation;
            if (n.mode != Navigation.Mode.Explicit || b == alvo)
                continue;

            if (n.selectOnDown == alvo) n.selectOnDown = doAlvo.selectOnDown;
            if (n.selectOnUp == alvo) n.selectOnUp = doAlvo.selectOnUp;
            if (n.selectOnLeft == alvo) n.selectOnLeft = doAlvo.selectOnLeft;
            if (n.selectOnRight == alvo) n.selectOnRight = doAlvo.selectOnRight;
            b.navigation = n;
        }

        alvo.gameObject.SetActive(false);
    }
}
