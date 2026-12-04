using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Enregistre ce que l'AudioListener entend (le mixage final) dans un fichier WAV. Sert aux vérifications automatiques ; à poser sur la caméra.
public class ListenerRecorder : MonoBehaviour
{
    public bool recording;
    readonly List<float> data = new List<float>(); int channels = 2;

    void OnAudioFilterRead(float[] d, int ch) { if (!recording) return; channels = ch; lock (data) data.AddRange(d); }

    public void Clear() { lock (data) data.Clear(); }

    public void Save(string path)
    {
        float[] s; lock (data) s = data.ToArray();
        int sr = AudioSettings.outputSampleRate;
        using (var w = new BinaryWriter(File.Create(path)))
        {
            int bytes = s.Length * 2;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(sr); w.Write(sr * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
            foreach (var v in s) w.Write((short)Mathf.Clamp(v * 32767f, -32768f, 32767f));
        }
        Debug.Log($"[Recorder] {path}: {s.Length / channels / (float)sr:0.00} s, {channels} ch, {sr} Hz");
    }
}
