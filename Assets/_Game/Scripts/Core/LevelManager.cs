using UnityEngine;

/// <summary>
/// Controla o que e especifico de uma fase: onde o jogador nasce e o respawn
/// no checkpoint. Coloque um destes em cada cena de gameplay.
/// </summary>
public class LevelManager : MonoBehaviour
{
    [Header("Referencias da fase")]
    [Tooltip("Objeto vazio marcando onde o jogador comeca a fase.")]
    [SerializeField] private Transform pontoDeNascimento;
    [Tooltip("O jogador ja presente na cena. Se ficar vazio, e procurado pela tag Player.")]
    [SerializeField] private Transform jogador;

    private void Start()
    {
        GarantirGameManager();

        if (jogador == null)
        {
            GameObject encontrado = GameObject.FindGameObjectWithTag("Player");
            if (encontrado != null)
                jogador = encontrado.transform;
        }

        if (jogador == null)
        {
            Debug.LogWarning("[LevelManager] Nenhum jogador encontrado na cena.", this);
            return;
        }

        // Nasce no checkpoint salvo; se nao houver, no ponto de nascimento da fase.
        Vector3 padrao = pontoDeNascimento != null ? pontoDeNascimento.position : jogador.position;
        Vector3 nascimento = GameManager.Instance.PontoDeNascimento(padrao);

        // Online: o heroi da cena e so um molde. Cada maquina cria o seu pela
        // rede (o prefab vem de Resources/Prefabs) e o do parceiro aparece
        // sozinho, azulado, como fantasma controlado por ele.
        if (RedeOnline.Ativa)
        {
            Destroy(jogador.gameObject);
            GameObject meu = RedeOnline.Instanciar("Jogador", nascimento);
            jogador = meu != null ? meu.transform : null;
            return;
        }

        jogador.position = nascimento;

        PlayerController2D primeiro = jogador.GetComponent<PlayerController2D>();
        if (primeiro != null)
            primeiro.DefinirJogador(1);

        if (GameManager.Instance.Jogadores >= 2)
            CriarSegundoJogador();
    }

    /// <summary>
    /// Modo de dois jogadores: o segundo heroi e uma copia do primeiro, tingida
    /// de azul, que le o controle. Os dois ganham o limite de tela, para nenhum
    /// sumir pela borda enquanto a camera enquadra o meio dos dois.
    /// </summary>
    private void CriarSegundoJogador()
    {
        GameObject segundo = Instantiate(jogador.gameObject, jogador.position + new Vector3(-1.2f, 0f, 0f), Quaternion.identity);
        segundo.name = "Jogador2";

        PlayerController2D controlador = segundo.GetComponent<PlayerController2D>();
        if (controlador != null)
            controlador.DefinirJogador(2);

        foreach (SpriteRenderer sr in segundo.GetComponentsInChildren<SpriteRenderer>())
            sr.color = new Color(0.62f, 0.84f, 1f);

        jogador.gameObject.AddComponent<LimiteDaCamera>();
        segundo.AddComponent<LimiteDaCamera>();
    }

    /// <summary>
    /// Cria um GameManager caso a cena tenha sido aberta direto no Editor,
    /// sem passar pelo menu. Evita NullReferenceException durante os testes.
    /// </summary>
    private static void GarantirGameManager()
    {
        if (GameManager.Instance != null)
            return;

        GameObject go = new GameObject("GameManager (criado automaticamente)");
        go.AddComponent<GameManager>();
    }
}
