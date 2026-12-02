#if PUN_2_OR_NEWER
using System.Collections.Generic;
using Photon.Pun;
using UnityEngine;

/// <summary>
/// Componente de rede dos objetos do mundo (inimigos, chefes, plataformas,
/// projeteis). Quem simula e o dono do PhotonView: objetos de cena sao do
/// mestre, objetos instanciados sao de quem os criou. Nos outros clientes
/// este script desliga os comportamentos listados, deixa o corpo cinematico e
/// so repete a posicao e o lado que chegam pela rede. Colisores continuam
/// ligados: e por eles que o heroi local toma dano ou pisa no inimigo.
/// </summary>
public class ObjetoOnline : MonoBehaviourPun, IPunObservable
{
    [Tooltip("Manda posicao e lado do sprite pela rede. Desligue em objetos parados.")]
    [SerializeField] private bool sincronizarPosicao = true;
    [Tooltip("Scripts que so rodam no dono: EnemyPatrol, Boss, MovingPlatform...")]
    [SerializeField] private Behaviour[] soNoDono;

    private Vector3 posicaoRede;
    private bool flipRede;
    private float escalaXRede;
    private SpriteRenderer sprite;
    private Rigidbody2D rb;
    private bool proxy;

    private void Awake()
    {
        sprite = GetComponentInChildren<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        posicaoRede = transform.position;
        escalaXRede = transform.localScale.x;
    }

    private void Start()
    {
        if (!RedeOnline.Ativa)
        {
            enabled = false;   // jogo local: este componente nao faz nada
            return;
        }

        if (photonView.IsMine)
            return;

        proxy = true;
        if (soNoDono != null)
            foreach (Behaviour b in soNoDono)
                if (b != null) b.enabled = false;

        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.linearVelocity = Vector2.zero;
        }
    }

    private void Update()
    {
        if (!proxy || !sincronizarPosicao)
            return;

        transform.position = Vector3.Lerp(transform.position, posicaoRede, 14f * Time.deltaTime);
        if (sprite != null)
            sprite.flipX = flipRede;

        Vector3 escala = transform.localScale;
        escala.x = escalaXRede;
        transform.localScale = escala;
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (!sincronizarPosicao)
            return;

        if (stream.IsWriting)
        {
            stream.SendNext(transform.position);
            stream.SendNext(sprite != null && sprite.flipX);
            stream.SendNext(transform.localScale.x);
        }
        else
        {
            posicaoRede = (Vector3)stream.ReceiveNext();
            flipRede = (bool)stream.ReceiveNext();
            escalaXRede = (float)stream.ReceiveNext();
        }
    }

    /// <summary>Um cliente pediu para sumir com este objeto de cena: so o mestre pode.</summary>
    [PunRPC]
    public void DestruirPeloMestreRPC()
    {
        if (PhotonNetwork.IsMasterClient)
            PhotonNetwork.Destroy(gameObject);
    }

    /// <summary>Usado pelo gerador: quais scripts ficam so no dono.</summary>
    public void Configurar(bool posicao, List<Behaviour> donos)
    {
        sincronizarPosicao = posicao;
        soNoDono = donos.ToArray();
    }
}
#endif
