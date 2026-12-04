using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Le relevé en bas du panneau : pour chaque Écho, où il se trouve par rapport à la tête de l'auditeur (distance, azimut, élévation),
// sa vitesse, et si la paroi est entre lui et l'auditeur. On lit ainsi à l'écran ce que l'on est en train d'entendre.
public class Affichage : MonoBehaviour
{
    public Simulation sim;
    public Text texte;
    readonly StringBuilder sb = new StringBuilder();

    void LateUpdate()
    {
        if (sim == null || texte == null) return;
        sb.Clear();
        for (int i = 0; i < sim.echos.Length; i++)
        {
            var e = sim.echos[i];
            sb.Append("Écho ").Append(i + 1).Append("   ");
            if (!e.Allume) { sb.Append("éteint\n"); continue; }
            Vector3 r = sim.auditeur.InverseTransformPoint(e.transform.position);
            float d = r.magnitude, az = Mathf.Atan2(r.x, r.z) * Mathf.Rad2Deg, el = Mathf.Asin(Mathf.Clamp(r.y / Mathf.Max(d, 1e-4f), -1f, 1f)) * Mathf.Rad2Deg;
            string cote = Mathf.Abs(az) < 15f ? "devant" : Mathf.Abs(az) > 165f ? "derrière" : az > 0f ? "à droite" : "à gauche";
            sb.Append(d.ToString("0.0")).Append(" m   ").Append(az.ToString("+0;-0")).Append("° (").Append(cote).Append(")   élévation ").Append(el.ToString("+0;-0"))
              .Append("°   ").Append(e.VitesseMesuree.ToString("0.0")).Append(" m/s");
            if (sim.ParoiEntre(i)) sb.Append("   · derrière la paroi");
            sb.Append('\n');
        }
        sb.Append("Paroi   ").Append(sim.occultant.visible ? sim.occultant.Nom : "masquée");
        texte.text = sb.ToString();
    }
}
