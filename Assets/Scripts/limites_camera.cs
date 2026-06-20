using UnityEngine;

public class Camera_limite : MonoBehaviour
{
    public Transform jogador;

    public float limiteEsquerda = -8f;
    public float limiteDireita = 8f;
    public float limiteCima = 4f;
    public float limiteBaixo = -4f;

    private float camHalfHeight;
    private float camHalfWidth;

    void Start()
    {
        Camera cam = GetComponent<Camera>();
        camHalfHeight = cam.orthographicSize;
        camHalfWidth = cam.orthographicSize * cam.aspect;
    }

    void LateUpdate()
    {
        // Follow player
        Vector3 pos = new Vector3(jogador.position.x, jogador.position.y, transform.position.z);

        // Clamp to room bounds
        pos.x = Mathf.Clamp(pos.x, limiteEsquerda + camHalfWidth, limiteDireita - camHalfWidth);
        pos.y = Mathf.Clamp(pos.y, limiteBaixo + camHalfHeight, limiteCima - camHalfHeight);

        transform.position = pos;
    }
}