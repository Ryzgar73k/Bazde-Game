using UnityEngine;
using UnityEngine.Scripting;

/// <summary>
/// Bayrak mesh'ini her karede düşük maliyetle, çift frekanslı rüzgar dalgasıyla deforme eder.
/// </summary>
[Preserve]
public class MenuFlagWave : MonoBehaviour
{
    public float flagWidth = 3.2f;
    public float waveSpeed = 3.6f;
    public float waveAmplitude = 0.24f;
    public float waveFrequency = 2.1f;

    private MeshFilter meshFilter;
    private Mesh mesh;
    private Vector3[] baseVertices;
    private Vector3[] workingVertices;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        if (meshFilter == null || meshFilter.sharedMesh == null)
        {
            enabled = false;
            return;
        }

        mesh = meshFilter.mesh;
        mesh.MarkDynamic();

        baseVertices = mesh.vertices;
        workingVertices = new Vector3[baseVertices.Length];
    }

    private void Update()
    {
        if (mesh == null || baseVertices == null || workingVertices == null)
            return;

        float t = Time.time;
        float invWidth = flagWidth > 0.0001f ? 1f / flagWidth : 0f;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 v = baseVertices[i];

            float pin = Mathf.Clamp01(v.x * invWidth);
            pin *= pin;

            float primary = Mathf.Sin(v.x * waveFrequency - t * waveSpeed);
            float secondary = Mathf.Sin(v.x * waveFrequency * 2.17f - t * waveSpeed * 1.63f) * 0.42f;
            float zOffset = (primary + secondary) * waveAmplitude * pin;

            float flutter = Mathf.Sin(v.x * waveFrequency * 1.5f - t * waveSpeed * 1.31f)
                            * waveAmplitude * 0.16f * pin;

            workingVertices[i] = new Vector3(v.x, v.y + flutter, v.z + zOffset);
        }

        mesh.vertices = workingVertices;
        mesh.RecalculateNormals();
    }

    private void OnDestroy()
    {
        if (mesh != null)
            Destroy(mesh);
    }
}
