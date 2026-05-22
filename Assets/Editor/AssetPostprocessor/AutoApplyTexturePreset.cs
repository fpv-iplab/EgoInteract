using UnityEditor;

public class AutoApplyTexturePreset : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith("Assets/Models/Environments/HM3D"))
        {
            TextureImporter ti = (TextureImporter)assetImporter;
            ti.maxTextureSize = 1024;
        }
    }
}
