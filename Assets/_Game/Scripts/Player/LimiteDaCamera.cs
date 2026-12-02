using UnityEngine;

/// <summary>
/// Modo de dois jogadores: segura o heroi dentro da tela pelos lados. A camera
/// enquadra o meio dos dois, entao sem isto um deles podia correr para fora da
/// imagem e continuar jogando as cegas. Adicionado pelo LevelManager.
/// </summary>
public class LimiteDaCamera : MonoBehaviour
{
    [Tooltip("Folga da borda da tela ate o centro do heroi.")]
    [SerializeField] private float margem = 0.7f;

    private Rigidbody2D rb;
    private Camera cam;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void LateUpdate()
    {
        if (cam == null)
            cam = Camera.main;
        if (cam == null)
            return;

        float meiaLargura = cam.orthographicSize * cam.aspect;
        float esquerda = cam.transform.position.x - meiaLargura + margem;
        float direita = cam.transform.position.x + meiaLargura - margem;

        Vector3 posicao = transform.position;
        if (posicao.x >= esquerda && posicao.x <= direita)
            return;

        posicao.x = Mathf.Clamp(posicao.x, esquerda, direita);
        transform.position = posicao;

        // Na borda, corta a velocidade que empurra para fora; a de voltar fica.
        if (rb != null)
        {
            bool empurrandoParaFora = (posicao.x <= esquerda && rb.linearVelocity.x < 0f)
                                   || (posicao.x >= direita && rb.linearVelocity.x > 0f);
            if (empurrandoParaFora)
                rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        }
    }
}
