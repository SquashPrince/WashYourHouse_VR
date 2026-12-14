using System.Collections.Generic;
using UnityEngine;
using static PaintShaderProperty;

[CreateAssetMenu(fileName = "DirtStyle", menuName = "Painter/Dirt Style")]
public class DirtStyle : ScriptableObject
{
    [SerializeField] private Color[] _dirtColors;
    [SerializeField] private Texture[] _dirtNoises;
    [SerializeField] private float _minNoiseBlend = 0.01f;
    [SerializeField] private float _maxNoiseBlend = 1f;

    public void Apply(List<Material> materials)
    {
        Color color1 = RandomizeTarget(_dirtColors);
        Color color2 = RandomizeTarget(_dirtColors);

        Texture noise1 = RandomizeTarget(_dirtNoises);
        Texture noise2 = RandomizeTarget(_dirtNoises);

        float blendRatio = Random.Range(_minNoiseBlend, _maxNoiseBlend);

        Vector4 offset1 = new Vector4(Random.value, Random.value, 0, 0);
        Vector4 offset2 = new Vector4(Random.value, Random.value, 0, 0);

        foreach(Material material in materials)
        {
            material.SetColor(DIRT_COLOR_ID, color1);
            material.SetColor(DIRT_COLOR2_ID, color2);

            material.SetTexture(DIRT_NOISE_ID, noise1);
            material.SetTexture(DIRT_NOISE2_ID, noise2);

            material.SetFloat(NOISE_BLEND_ID, blendRatio);
            
            material.SetVector(DIRT_OFFSET_ID, offset1);
            material.SetVector(DIRT_OFFSET2_ID, offset2);
        }
    }

    private T RandomizeTarget<T>(T[] value)
    {
        int rand = Random.Range(0, value.Length);

        return value[rand];
    }
}
