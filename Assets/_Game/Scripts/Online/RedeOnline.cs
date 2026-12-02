using UnityEngine;

/// <summary>
/// Porta de entrada do modo online (Photon PUN 2). Todo o resto do jogo fala
/// com a rede so por aqui, com metodos estaticos: assim o projeto compila sem o
/// Photon instalado (a versao de baixo, vazia) e o online liga sozinho quando o
/// PUN 2 e importado da Asset Store, que define o simbolo PUN_2_OR_NEWER.
///
/// Modelo: duas pessoas numa sala. O dono da sala (mestre) e quem simula
/// inimigos, chefes e plataformas, carrega as fases e destroi objetos de rede;
/// cada jogador manda a propria posicao e cuida da propria vida. Eventos do
/// mundo (item pego, checkpoint, fim de fase, inimigo morto) viajam por RPC.
/// </summary>
#if PUN_2_OR_NEWER
public class RedeOnline : Photon.Pun.MonoBehaviourPunCallbacks
{
    public enum Alvo { Todos, Outros, Mestre, TodosComBuffer }

    public static RedeOnline Instance { get; private set; }

    /// <summary>
    /// Regiao dos servidores do Photon: "sa" e America do Sul (Sao Paulo).
    /// Todos os jogadores precisam estar na mesma para se encontrarem.
    /// </summary>
    private const string RegiaoDoServidor = "sa";

    /// <summary>O pacote do Photon esta no projeto: o modo online existe.</summary>
    public static bool Disponivel => true;

    /// <summary>Estamos numa sala: o jogo deve se comportar como online.</summary>
    public static bool Ativa => Photon.Pun.PhotonNetwork.InRoom;

    /// <summary>Quem manda na simulacao. Fora de uma sala, todo mundo e mestre.</summary>
    public static bool EhMestre => !Ativa || Photon.Pun.PhotonNetwork.IsMasterClient;

    public static string Status { get; private set; } = "";
    public static event System.Action<string> OnStatus;

    public static int JogadoresNaSala => Ativa ? Photon.Pun.PhotonNetwork.CurrentRoom.PlayerCount : 0;
    public static bool Conectando { get; private set; }

    /// <summary>A caminho de uma sala: conectando ao servidor ou ja procurando sala.</summary>
    public static bool Tentando => querEntrar && !Photon.Pun.PhotonNetwork.InRoom
        && (Conectando || Photon.Pun.PhotonNetwork.IsConnected);

    /// <summary>O heroi desta maquina (null fora de uma fase).</summary>
    public static GameObject JogadorLocal => JogadorOnline.Local != null ? JogadorOnline.Local.gameObject : null;

    /// <summary>O heroi do parceiro, se estiver vivo.</summary>
    public static Transform ParceiroVivo() => JogadorOnline.ParceiroVivo();

    private static bool querEntrar;

    /// <summary>Quedas seguidas na tela online antes de desistir de reconectar sozinho.</summary>
    private const int MaximoDeReconexoes = 3;
    private static int reconexoes;

    /// <summary>
    /// A conexao caiu no meio de uma fase. O Photon apaga os objetos de rede ao
    /// desconectar (inclusive o heroi daqui), entao o jogo volta ao menu; o menu
    /// usa isto para abrir a tela online explicando o que houve.
    /// </summary>
    public static bool CaiuNaPartida { get; private set; }

    /// <summary>Le e apaga o aviso de queda (para o menu mostrar uma vez so).</summary>
    public static bool ConsumirQuedaNaPartida()
    {
        bool caiu = CaiuNaPartida;
        CaiuNaPartida = false;
        return caiu;
    }

    private static RedeOnline Garantir()
    {
        if (Instance != null)
            return Instance;

        GameObject go = new GameObject("RedeOnline (Photon)");
        DontDestroyOnLoad(go);
        return go.AddComponent<RedeOnline>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private static void Definir(string status)
    {
        Status = status;
        Debug.Log("[Online] " + status);
        OnStatus?.Invoke(status);
    }

    // ----------------- Entrar e sair -----------------

    /// <summary>
    /// Conecta ao Photon e entra numa sala de 2 (cria se nao houver). Nao ha
    /// codigo para digitar: os dois apertam ONLINE e caem juntos na mesma sala.
    /// </summary>
    public static void EntrarNumaSala()
    {
        Garantir();
        querEntrar = true;
        reconexoes = 0;
        SegundoPlano.ManterVivo(true);

        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            Definir("Na sala (" + JogadoresNaSala + "/2)");
            return;
        }

        Photon.Pun.PhotonNetwork.AutomaticallySyncScene = true;
        Photon.Pun.PhotonNetwork.GameVersion = "1";

        if (!Photon.Pun.PhotonNetwork.IsConnected)
        {
            Conectando = true;
            Definir("Conectando ao Photon...");

            // Regiao fixa. Sem isto o Photon escolhe pelo menor ping de cada
            // maquina, e dois jogadores podem cair em servidores diferentes -
            // ai um nunca acha a sala do outro. Fixa aqui, e nao no
            // PhotonServerSettings, para valer em qualquer build sem depender de
            // ninguem lembrar de mexer na configuracao.
            Photon.Pun.PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = RegiaoDoServidor;
            Photon.Pun.PhotonNetwork.ConnectUsingSettings();
            return;
        }

        if (Photon.Pun.PhotonNetwork.IsConnectedAndReady)
            ProcurarSala();
    }

    private static void ProcurarSala()
    {
        Definir("Procurando sala...");
        var opcoes = new Photon.Realtime.RoomOptions { MaxPlayers = 2 };
        Photon.Pun.PhotonNetwork.JoinRandomOrCreateRoom(roomOptions: opcoes);
    }

    public static void Sair()
    {
        querEntrar = false;
        SegundoPlano.ManterVivo(false);
        if (Photon.Pun.PhotonNetwork.InRoom)
            Photon.Pun.PhotonNetwork.LeaveRoom();
        Definir("Fora da sala");
    }

    /// <summary>Estamos no menu principal (e nao numa fase ou cutscene)?</summary>
    private static bool NoMenu => FindFirstObjectByType<MainMenuController>() != null;

    /// <summary>Tenta de novo depois de uma queda na tela online.</summary>
    private void Reconectar()
    {
        if (!querEntrar || Photon.Pun.PhotonNetwork.IsConnected)
            return;

        Conectando = true;
        Photon.Pun.PhotonNetwork.PhotonServerSettings.AppSettings.FixedRegion = RegiaoDoServidor;
        Photon.Pun.PhotonNetwork.ConnectUsingSettings();
    }

    /// <summary>Quedas que nao adianta repetir: tentar de novo daria no mesmo erro.</summary>
    private static bool QuedaDefinitiva(Photon.Realtime.DisconnectCause causa)
    {
        switch (causa)
        {
            case Photon.Realtime.DisconnectCause.DisconnectByClientLogic:
            case Photon.Realtime.DisconnectCause.InvalidAuthentication:
            case Photon.Realtime.DisconnectCause.CustomAuthenticationFailed:
            case Photon.Realtime.DisconnectCause.AuthenticationTicketExpired:
            case Photon.Realtime.DisconnectCause.InvalidRegion:
            case Photon.Realtime.DisconnectCause.MaxCcuReached:
            case Photon.Realtime.DisconnectCause.OperationNotAllowedInCurrentState:
                return true;
            default:
                return false;
        }
    }

    /// <summary>O motivo da queda em portugues, para a tela online.</summary>
    private static string ExplicarQueda(Photon.Realtime.DisconnectCause causa)
    {
        switch (causa)
        {
            case Photon.Realtime.DisconnectCause.ClientTimeout:
            case Photon.Realtime.DisconnectCause.ServerTimeout:
                return "a conexão ficou sem resposta";
            case Photon.Realtime.DisconnectCause.ExceptionOnConnect:
            case Photon.Realtime.DisconnectCause.Exception:
            case Photon.Realtime.DisconnectCause.DnsExceptionOnConnect:
                return "sem internet ou servidor fora do ar";
            case Photon.Realtime.DisconnectCause.MaxCcuReached:
                return "servidor cheio (limite de 20 jogadores do plano grátis)";
            case Photon.Realtime.DisconnectCause.InvalidAuthentication:
                return "App ID do Photon inválido";
            default:
                return causa.ToString();
        }
    }

    /// <summary>So o mestre: carrega a cena para todo mundo (AutomaticallySyncScene).</summary>
    public static void CarregarCena(string nome)
    {
        if (Photon.Pun.PhotonNetwork.IsMasterClient)
            Photon.Pun.PhotonNetwork.LoadLevel(nome);
    }

    // ----------------- Objetos de rede -----------------

    /// <summary>Cria um objeto para todos. O prefab precisa estar em Resources/Prefabs.</summary>
    public static GameObject Instanciar(string prefab, Vector3 posicao)
    {
        return Photon.Pun.PhotonNetwork.Instantiate("Prefabs/" + prefab, posicao, Quaternion.identity);
    }

    /// <summary>
    /// Este objeto e simulado aqui? Fora de uma sala e sempre sim: o PhotonView
    /// existe nos prefabs mesmo no jogo local, e desconectado o IsMine da falso.
    /// </summary>
    public static bool EhDono(GameObject go)
    {
        if (!Ativa)
            return true;

        var pv = go.GetComponent<Photon.Pun.PhotonView>();
        return pv == null || pv.IsMine;
    }

    /// <summary>O colisor pertence ao heroi desta maquina (e nao ao fantasma do parceiro)?</summary>
    public static bool EhDono(Component componente)
    {
        if (!Ativa)
            return true;

        var pv = componente.GetComponentInParent<Photon.Pun.PhotonView>();
        return pv == null || pv.IsMine;
    }

    /// <summary>
    /// Some com um objeto de rede em todos. Objetos de cena so o mestre destroi;
    /// quem nao e mestre pede a ele por RPC (ObjetoOnline) e esconde o seu.
    /// </summary>
    public static void Destruir(GameObject go)
    {
        var pv = go.GetComponent<Photon.Pun.PhotonView>();
        if (pv == null || !Ativa)
        {
            Destroy(go);
            return;
        }

        if (pv.IsMine || Photon.Pun.PhotonNetwork.IsMasterClient)
        {
            Photon.Pun.PhotonNetwork.Destroy(go);
            return;
        }

        go.SetActive(false);
        pv.RPC(nameof(ObjetoOnline.DestruirPeloMestreRPC), Photon.Pun.RpcTarget.MasterClient);
    }

    /// <summary>Chama um [PunRPC] num objeto com PhotonView. Devolve false se o objeto nao tem rede.</summary>
    public static bool Rpc(GameObject go, string metodo, Alvo alvo, params object[] argumentos)
    {
        if (!Ativa)
            return false;

        var pv = go.GetComponent<Photon.Pun.PhotonView>();
        if (pv == null)
            return false;

        pv.RPC(metodo, Converter(alvo), argumentos);
        return true;
    }

    /// <summary>
    /// Avisa o parceiro de algo que aconteceu aqui (item pego, checkpoint, fim
    /// de fase, arena). O RPC vai pelo PhotonView do heroi local: os metodos
    /// estao em JogadorOnline.
    /// </summary>
    public static bool AvisarOutros(string metodo, params object[] argumentos)
    {
        if (!Ativa || JogadorOnline.Local == null)
            return false;

        JogadorOnline.Local.photonView.RPC(metodo, Photon.Pun.RpcTarget.Others, argumentos);
        return true;
    }

    private static Photon.Pun.RpcTarget Converter(Alvo alvo)
    {
        switch (alvo)
        {
            case Alvo.Outros: return Photon.Pun.RpcTarget.Others;
            case Alvo.Mestre: return Photon.Pun.RpcTarget.MasterClient;
            case Alvo.TodosComBuffer: return Photon.Pun.RpcTarget.AllBuffered;
            default: return Photon.Pun.RpcTarget.All;
        }
    }

    // ----------------- Callbacks do Photon -----------------

    public override void OnConnectedToMaster()
    {
        Conectando = false;
        Definir("Conectado");
        if (querEntrar && !Photon.Pun.PhotonNetwork.InRoom)
            ProcurarSala();
    }

    public override void OnJoinedRoom()
    {
        reconexoes = 0;
        Definir("Na sala (" + JogadoresNaSala + "/2)"
            + (Photon.Pun.PhotonNetwork.IsMasterClient ? "\nVocê é o dono: aperte COMEÇAR quando o parceiro entrar" : "\nEsperando o dono da sala começar"));
    }

    public override void OnPlayerEnteredRoom(Photon.Realtime.Player jogador)
    {
        Definir("Parceiro entrou (" + JogadoresNaSala + "/2)"
            + (Photon.Pun.PhotonNetwork.IsMasterClient ? "\nAperte COMEÇAR" : "\nEsperando o dono da sala começar"));
    }

    public override void OnPlayerLeftRoom(Photon.Realtime.Player jogador)
    {
        Definir("Parceiro saiu (" + JogadoresNaSala + "/2)");
    }

    public override void OnJoinRandomFailed(short codigo, string mensagem)
    {
        Definir("Não achou sala: " + mensagem);
    }

    public override void OnCreateRoomFailed(short codigo, string mensagem)
    {
        Definir("Falha ao criar sala: " + mensagem);
    }

    public override void OnDisconnected(Photon.Realtime.DisconnectCause causa)
    {
        Conectando = false;
        string motivo = ExplicarQueda(causa);

        // Saiu de proposito (VOLTAR) ou o motivo nao se resolve tentando de novo.
        if (!querEntrar || QuedaDefinitiva(causa))
        {
            SegundoPlano.ManterVivo(false);
            Definir("Desconectado: " + motivo);
            return;
        }

        // Caiu no meio de uma fase: o Photon ja apagou os herois de rede, nao da
        // para continuar. Volta ao menu, que abre a tela online com o aviso.
        if (!NoMenu)
        {
            querEntrar = false;
            SegundoPlano.ManterVivo(false);
            CaiuNaPartida = true;
            Definir("A conexão caiu no meio da partida (" + motivo + ").\nAperte VOLTAR e depois ONLINE para jogar de novo.");
            GameManager.Garantir().VoltarAoMenu();
            return;
        }

        // Ainda na tela online, esperando o parceiro: tenta de novo sozinho.
        if (reconexoes < MaximoDeReconexoes)
        {
            reconexoes++;
            Definir("A conexão caiu (" + motivo + ").\nReconectando... (" + reconexoes + "/" + MaximoDeReconexoes + ")");
            Invoke(nameof(Reconectar), 1f);
            return;
        }

        querEntrar = false;
        SegundoPlano.ManterVivo(false);
        Definir("Desconectado: " + motivo + ".\nAperte VOLTAR e depois ONLINE para tentar de novo.");
    }

    public override void OnLeftRoom()
    {
        Definir("Saiu da sala");
    }
}
#else
/// <summary>Sem o Photon no projeto: tudo desligado, o jogo segue local.</summary>
public static class RedeOnline
{
    public enum Alvo { Todos, Outros, Mestre, TodosComBuffer }

    /// <summary>Sem o Photon nao ha online: o menu esconde o botao.</summary>
    public static bool Disponivel => false;

    public static bool Ativa => false;
    public static bool EhMestre => true;
    public static string Status => "PHOTON PUN 2 NAO INSTALADO\n\nImporte o pacote \"PUN 2 - FREE\" da Asset Store\ne coloque o App ID no PUN Wizard.";
    public static int JogadoresNaSala => 0;
    public static bool Conectando => false;
    public static bool Tentando => false;
    public static GameObject JogadorLocal => null;
    public static Transform ParceiroVivo() => null;
    public static bool CaiuNaPartida => false;
    public static bool ConsumirQuedaNaPartida() => false;

#pragma warning disable CS0067
    public static event System.Action<string> OnStatus;
#pragma warning restore CS0067

    public static void EntrarNumaSala() { Debug.LogWarning("[Online] Importe o Photon PUN 2 (Asset Store) para jogar online."); }
    public static void Sair() { }
    public static void CarregarCena(string nome) { }
    public static GameObject Instanciar(string prefab, Vector3 posicao) => null;
    public static bool EhDono(GameObject go) => true;
    public static bool EhDono(Component componente) => true;
    public static void Destruir(GameObject go) { Object.Destroy(go); }
    public static bool Rpc(GameObject go, string metodo, Alvo alvo, params object[] argumentos) => false;
    public static bool AvisarOutros(string metodo, params object[] argumentos) => false;
}

// Sem o Photon, [PunRPC] vira um atributo vazio: os metodos marcados nos
// scripts do jogo continuam compilando e sao chamados so localmente.
namespace Photon.Pun
{
    [System.AttributeUsage(System.AttributeTargets.Method)]
    public class PunRPC : System.Attribute { }
}
#endif
