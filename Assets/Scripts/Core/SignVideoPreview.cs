using System.IO;
using ArSL.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ArSL.Core
{
    /// <summary>
    /// Reusable looping silent MP4 previewer for sign videos stored in StreamingAssets/العائله.
    /// Keeps the underlying fallback sprite visible until the first video frame is ready.
    /// </summary>
    public class SignVideoPreview : MonoBehaviour
    {
        private VideoPlayer _player;
        private RawImage _rawImage;
        private RenderTexture _renderTexture;
        private string _currentPath;

        public static SignVideoPreview AttachTo(Transform container, float padding = 10f)
        {
            GameObject go = new GameObject("SignVideoPreview", typeof(RectTransform), typeof(SignVideoPreview));
            go.transform.SetParent(container, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            UiTheme.StretchFill(rt, padding);

            SignVideoPreview preview = go.GetComponent<SignVideoPreview>();
            preview.Initialize();
            return preview;
        }

        private void Initialize()
        {
            _renderTexture = new RenderTexture(640, 360, 0, RenderTextureFormat.ARGB32);
            _renderTexture.Create();

            _rawImage = gameObject.AddComponent<RawImage>();
            _rawImage.texture = _renderTexture;
            _rawImage.color = Color.white;

            AspectRatioFitter fitter = gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = 16f / 9f;

            _player = gameObject.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.isLooping = true;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _renderTexture;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.skipOnDrop = true;
            _player.source = VideoSource.Url;
            _player.prepareCompleted += OnVideoPrepared;

            gameObject.SetActive(false);
        }

        public bool PlayVideoFile(string videoFileName)
        {
            if (string.IsNullOrEmpty(videoFileName))
            {
                Stop();
                return false;
            }

            string path = ResolveVideoPath(videoFileName);
            if (string.IsNullOrEmpty(path))
            {
                Stop();
                return false;
            }

            if (_currentPath == path && gameObject.activeSelf && _player.isPlaying)
                return true;

            _currentPath = path;
            gameObject.SetActive(true);
            _rawImage.enabled = false;
            _player.Stop();
            _player.url = path;
            _player.Prepare();
            return true;
        }

        public void Stop()
        {
            _currentPath = null;
            if (_player != null)
                _player.Stop();
            if (_rawImage != null)
                _rawImage.enabled = false;
            if (gameObject != null)
                gameObject.SetActive(false);
        }

        private void OnVideoPrepared(VideoPlayer source)
        {
            if (!gameObject.activeInHierarchy) return;
            _rawImage.enabled = true;
            source.Play();
        }

        private static string ResolveVideoPath(string fileName)
        {
            string normalized = fileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            string streamingDirect = Path.Combine(Application.streamingAssetsPath, normalized);
            if (File.Exists(streamingDirect))
                return streamingDirect;

            string scratchDirect = Path.Combine(@"C:\Users\abdul\.gemini\antigravity\scratch", normalized);
            if (File.Exists(scratchDirect))
                return scratchDirect;

            string streamingFamily = Path.Combine(Application.streamingAssetsPath, "العائله", normalized);
            if (File.Exists(streamingFamily))
                return streamingFamily;

            string streamingDays = Path.Combine(Application.streamingAssetsPath, "ايام_الاسبوع", normalized);
            if (File.Exists(streamingDays))
                return streamingDays;

            return null;
        }

        private void OnDestroy()
        {
            if (_player != null)
                _player.prepareCompleted -= OnVideoPrepared;
            if (_renderTexture != null)
            {
                _renderTexture.Release();
                Destroy(_renderTexture);
            }
        }
    }
}
