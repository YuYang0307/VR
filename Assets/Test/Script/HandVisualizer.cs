using UnityEngine;
using UnityEngine.UI;
using Klak.TestTools;
using MediaPipe.HandPose;

public sealed class HandVisualizer : MonoBehaviour
{
    #region Editable attributes

    [SerializeField] ImageSource _source = null;
    [Space]
    [SerializeField] ResourceSet _resources = null;
    [SerializeField] Shader _keyPointShader = null;
    [SerializeField] Shader _handRegionShader = null;
    [Space]
    [SerializeField] RawImage _mainUI = null;
    [SerializeField] RawImage _cropUI = null;
    [Space]
    [Tooltip("水平镜像画面(像照镜子)。开启后识别与骨架自动一致,不会错位")]
    [SerializeField] bool _mirror = true;

    #endregion

    #region Private members

    HandPipeline _pipeline;
    (Material keys, Material region) _material;
    RenderTexture _mirrorBuffer;

    #endregion

    #region MonoBehaviour implementation

    void Start()
    {
        _pipeline = new HandPipeline(_resources);
        _material = (new Material(_keyPointShader),
                     new Material(_handRegionShader));

        // Material initial setup
        _material.keys.SetBuffer("_KeyPoints", _pipeline.KeyPointBuffer);
        _material.region.SetBuffer("_Image", _pipeline.HandRegionCropBuffer);

        // UI setup
        _cropUI.material = _material.region;

        // 镜像缓冲:分辨率与 ImageSource 输出保持一致
        var res = _source.OutputResolution;
        _mirrorBuffer = new RenderTexture(res.x, res.y, 0);
        _mirrorBuffer.Create();
    }

    void OnDestroy()
    {
        _pipeline.Dispose();
        Destroy(_material.keys);
        Destroy(_material.region);
        if (_mirrorBuffer != null) Destroy(_mirrorBuffer);
    }

    void LateUpdate()
    {
        // 取本帧图像,并按需做水平镜像。
        // 关键:镜像发生在"喂给识别之前",所以识别出的关键点也处于
        // 镜像坐标系,骨架点与画面天然对齐,不会出现错位。
        Texture input = _source.Texture;
        if (_mirror && _mirrorBuffer != null)
        {
            // scale.x = -1、offset.x = 1 → 水平翻转
            Graphics.Blit(input, _mirrorBuffer, new Vector2(-1, 1), new Vector2(1, 0));
            input = _mirrorBuffer;
        }

        // Feed the (possibly mirrored) image to the Hand pose pipeline.
        _pipeline.ProcessImage(input);

        // UI update
        _mainUI.texture = input;
        _cropUI.texture = input;
    }

    void OnRenderObject()
    {
        // Key point circles
        _material.keys.SetPass(0);
        Graphics.DrawProceduralNow(MeshTopology.Triangles, 96, 21);

        // Skeleton lines
        _material.keys.SetPass(1);
        Graphics.DrawProceduralNow(MeshTopology.Lines, 2, 4 * 5 + 1);
    }

    #endregion
}
