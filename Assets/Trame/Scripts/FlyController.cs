using UnityEngine;
using UnityEngine.InputSystem;

// L'auditeur se déplace : ZQSD (WASD en QWERTY, mêmes touches physiques), A / E pour descendre / monter, Maj pour aller plus vite,
// clic droit maintenu pour tourner la tête. L'AudioListener est sur cette caméra : les oreilles sont là où est la caméra.
public class FlyController : MonoBehaviour
{
    public float speed = 3.5f, runFactor = 2.5f, lookSpeed = 0.15f;   // lookSpeed : degrés par pixel de souris
    float yaw, pitch;

    void Start() { var e = transform.eulerAngles; yaw = e.y; pitch = e.x > 180 ? e.x - 360 : e.x; }

    void Update()
    {
        if (KeyInput.RightMouse)
        {
            var md = KeyInput.MouseDelta; yaw += md.x * lookSpeed;
            pitch = Mathf.Clamp(pitch - md.y * lookSpeed, -80f, 80f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }
        Vector3 d = Vector3.zero;
        if (KeyInput.Held(Key.W)) d += transform.forward;
        if (KeyInput.Held(Key.S)) d -= transform.forward;
        if (KeyInput.Held(Key.D)) d += transform.right;
        if (KeyInput.Held(Key.A)) d -= transform.right;
        d.y = 0f;
        if (KeyInput.Held(Key.E)) d += Vector3.up;
        if (KeyInput.Held(Key.Q)) d -= Vector3.up;
        float v = speed * (KeyInput.Held(Key.LeftShift) ? runFactor : 1f);
        var p = transform.position + d.normalized * v * Time.deltaTime;
        p.y = Mathf.Clamp(p.y, 0.4f, 12f);
        transform.position = p;
    }
}
