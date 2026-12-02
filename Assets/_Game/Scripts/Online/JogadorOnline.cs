#if PUN_2_OR_NEWER
using Photon.Pun;
using UnityEngine;

/// <summary>
/// O heroi no modo online. Cada cliente instancia o seu (PhotonNetwork.Instantiate)
/// e manda posicao, lado e vida pela rede; o do parceiro aparece azulado, sem
/// input, com o corpo cinematico seguindo a posicao recebida. O Animator do
/// parceiro e sincronizado pelo PhotonAnimatorView (configurado no gerador).
///
/// Convencao usada pelo resto do jogo: o heroi local e o jogador 1 e o parceiro
/// e o jogador 2 - a HUD, a camera e o gato ja sabem lidar com isso.
///
/// Tambem carrega os RPCs dos eventos do mundo (item, checkpoint, fim de fase,
/// arena do chefe): sao disparados por RedeOnline.AvisarOutros.
/// </summary>
public class JogadorOnline : MonoBehaviourPun, IPunObservable
{
    public static JogadorOnline Local { get; private set; }

    [SerializeField] private Color corDoParceiro = new Color(0.62f, 0.84f, 1f);

    private PlayerController2D controlador;
    private PlayerHealth vida;
    private Rigidbody2D rb;
    private Vector3 posicaoRede;
    private float escalaXRede;

    private void Awake()
    {
        // Jogo local (ou o clone do modo de dois jogadores): nao tem rede, e
        // desconectado o IsMine daria falso - o heroi viraria fantasma.
        if (!RedeOnline.Ativa)
        {
            enabled = false;
            return;
        }

        controlador = GetComponent<PlayerController2D>();
        vida = GetComponent<PlayerHealth>();
        rb = GetComponent<Rigidbody2D>();
        posicaoRede = transform.position;
        escalaXRede = transform.localScale.x;

        if (photonView.IsMine)
        {
            Local = this;
            gameObject.name = "Jogador (local)";
            if (controlador != null) controlador.DefinirJogador(1);
            return;
        }

        gameObject.name = "Parceiro (online)";
        if (controlador != null)
        {
            controlador.DefinirJogador(2);
            controlador.enabled = false;
        }

        PlayerAttack ataque = GetComponent<PlayerAttack>();
        if (ataque != null) ataque.enabled = false;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }

        // O parceiro nao toma dano aqui: a vida dele vem pela rede.
        if (vida != null)
            vida.TornarImune();

        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>())
            sr.color = corDoParceiro;
    }

    private void OnDestroy()
    {
        if (Local == this)
            Local = null;
    }

    private void Update()
    {
        if (photonView.IsMine)
            return;

        transform.position = Vector3.Lerp(transform.position, posicaoRede, 14f * Time.deltaTime);

        Vector3 escala = transform.localScale;
        escala.x = escalaXRede;
        transform.localScale = escala;
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(transform.position);
            stream.SendNext(transform.localScale.x);
            stream.SendNext(vida != null ? vida.VidaAtual : 0);
            stream.SendNext(vida != null ? vida.VidaMaxima : 0);
            stream.SendNext(vida != null && vida.Morto);
        }
        else
        {
            posicaoRede = (Vector3)stream.ReceiveNext();
            escalaXRede = (float)stream.ReceiveNext();
            int atual = (int)stream.ReceiveNext();
            int maxima = (int)stream.ReceiveNext();
            bool morto = (bool)stream.ReceiveNext();

            if (vida != null)
                vida.EspelharVida(atual, maxima, morto);
        }
    }

    /// <summary>O parceiro vivo, para quem morreu reaparecer do lado dele.</summary>
    public static Transform ParceiroVivo()
    {
        foreach (JogadorOnline j in FindObjectsByType<JogadorOnline>(FindObjectsSortMode.None))
        {
            if (j == Local)
                continue;

            PlayerHealth v = j.GetComponent<PlayerHealth>();
            if (v != null && !v.Morto)
                return j.transform;
        }

        return null;
    }

    // ----------------- Eventos do mundo (chegam do parceiro) -----------------

    [PunRPC] public void ItemColetadoRPC(Vector3 posicao) => Collectible.ColetarRemoto(posicao);
    [PunRPC] public void CheckpointRPC(Vector3 posicao) => Checkpoint.AtivarRemoto(posicao);
    [PunRPC] public void FimDeFaseRPC() => LevelEnd.ConcluirRemoto();
    [PunRPC] public void ArenaRPC(Vector3 posicaoDeQuemEntrou) => BossArena.AtivarRemoto(posicaoDeQuemEntrou);
}
#endif
