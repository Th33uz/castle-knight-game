using System.Collections;
using UnityEngine;

/// <summary>
/// Fim da fase (bandeira ou porta). Ao encostar, trava o jogador e carrega
/// a proxima cena da lista do Build Settings.
/// </summary>
public class LevelEnd : MonoBehaviour
{
    [Tooltip("Espera antes de trocar de cena, para dar tempo da animacao rodar.")]
    [SerializeField] private float atrasoParaTrocarDeFase = 1.2f;
    [SerializeField] private AudioClip somDeVitoria;

    private bool concluida;

    private void OnTriggerEnter2D(Collider2D outro)
    {
        if (concluida || !outro.CompareTag("Player") || !RedeOnline.EhDono(outro))
            return;

        RedeOnline.AvisarOutros("FimDeFaseRPC");
        Concluir(outro.gameObject);
    }

    /// <summary>Online: o parceiro chegou ao trofeu. A fase acaba para os dois (quem troca de cena e o dono da sala).</summary>
    public static void ConcluirRemoto()
    {
        foreach (LevelEnd fim in FindObjectsByType<LevelEnd>(FindObjectsSortMode.None))
            if (!fim.concluida)
                fim.Concluir(RedeOnline.JogadorLocal);
    }

    private void Concluir(GameObject jogador)
    {
        concluida = true;

        // Tira o controle para o jogador nao andar durante a transicao.
        PlayerController2D controlador = jogador != null ? jogador.GetComponent<PlayerController2D>() : null;
        if (controlador != null)
            controlador.DefinirControle(false);

        // A fase acabou: nada mais pode machucar (inimigo encostando, espinho,
        // bola de fogo no ar). Sem isso da para morrer no instante da vitoria.
        PlayerHealth vida = jogador != null ? jogador.GetComponent<PlayerHealth>() : null;
        if (vida != null)
            vida.TornarImune();

        Animator animator = GetComponentInChildren<Animator>();
        if (animator != null)
            animator.SetTrigger("Ativar");

        AudioManager.Sfx(somDeVitoria != null ? somDeVitoria : RetroSfx.Vitoria);

        StartCoroutine(IrParaProximaFase());
    }

    private IEnumerator IrParaProximaFase()
    {
        // Metade do tempo para a animacao do trofeu, metade escurecendo a tela.
        yield return new WaitForSeconds(atrasoParaTrocarDeFase * 0.5f);
        ScreenFader.Escurecer(atrasoParaTrocarDeFase * 0.5f);
        yield return new WaitForSeconds(atrasoParaTrocarDeFase * 0.5f);

        if (GameManager.Instance != null)
            GameManager.Instance.ProximaFase();
    }
}
