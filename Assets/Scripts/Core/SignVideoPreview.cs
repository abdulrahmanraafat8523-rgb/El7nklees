using System;
using System.Collections.Generic;
using System.IO;
using ArSL.UI;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ArSL.Core
{
    /// <summary>
    /// Reusable looping silent MP4 previewer for sign videos stored in StreamingAssets or Resources/SignVideos.
    /// Keeps the underlying fallback sprite visible until the first video frame is ready.
    /// </summary>
    public class SignVideoPreview : MonoBehaviour
    {
        private static readonly Dictionary<string, string> ResourceClipMap =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "ايام_الاسبوع/السبت.mp4", "SignVideos/day_saturday" },
                { "ايام_الاسبوع/الأحد.mp4", "SignVideos/day_sunday" },
                { "ايام_الاسبوع/الاثنين.mp4", "SignVideos/day_monday" },
                { "ايام_الاسبوع/الثلاثاء.mp4", "SignVideos/day_tuesday" },
                { "ايام_الاسبوع/الأربعاء.mp4", "SignVideos/day_wednesday" },
                { "ايام_الاسبوع/الخميس.mp4", "SignVideos/day_thursday" },
                { "ايام_الاسبوع/الجمعة.mp4", "SignVideos/day_friday" },
                { "العائله/أب.mp4", "SignVideos/fam_father" },
                { "العائله/أم.mp4", "SignVideos/fam_mother" },
                { "العائله/ابن.mp4", "SignVideos/fam_son" },
                { "العائله/ابنة.mp4", "SignVideos/fam_daughter" },
                { "العائله/أخ.mp4", "SignVideos/fam_brother" },
                { "العائله/أخت.mp4", "SignVideos/fam_sister" },
                { "العائله/جد.mp4", "SignVideos/fam_grandfather" },
                { "العائله/جدة.mp4", "SignVideos/fam_grandmother" },
                { "العائله/أسرة.mp4", "SignVideos/fam_family" },
            };

        private VideoPlayer _player;
        private RawImage _rawImage;
        private RenderTexture _renderTexture;
        private string _currentPath;
        private VideoClip _currentClip;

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

            VideoClip clip = null;
            string path = null;
#if !(UNITY_ANDROID && !UNITY_EDITOR)
            path = ResolveVideoPath(videoFileName);
#endif
            if (string.IsNullOrEmpty(path))
                clip = ResolveResourceClip(videoFileName);

            if (string.IsNullOrEmpty(path) && clip == null)
                path = ResolveVideoPath(videoFileName);

            if (string.IsNullOrEmpty(path) && clip == null)
            {
                Stop();
                return false;
            }

            string targetKey = !string.IsNullOrEmpty(path) ? path : clip.name;
            if (_currentPath == targetKey && _currentClip == clip && gameObject.activeSelf && _player.isPlaying)
                return true;

            _currentPath = targetKey;
            _currentClip = clip;
            gameObject.SetActive(true);
            _rawImage.enabled = false;
            _player.Stop();

            if (!string.IsNullOrEmpty(path))
            {
                _player.clip = null;
                _player.source = VideoSource.Url;
                _player.url = path;
            }
            else
            {
                _player.url = string.Empty;
                _player.source = VideoSource.VideoClip;
                _player.clip = clip;
            }

            _player.Prepare();
            return true;
        }

        private static VideoClip ResolveResourceClip(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return null;

            string key = fileName.Replace('\\', '/').TrimStart('/');
            if (ResourceClipMap.TryGetValue(key, out string resPath))
                return Resources.Load<VideoClip>(resPath);

            string fileOnly = Path.GetFileName(key);
            foreach (var kv in ResourceClipMap)
            {
                if (string.Equals(Path.GetFileName(kv.Key), fileOnly, StringComparison.OrdinalIgnoreCase))
                    return Resources.Load<VideoClip>(kv.Value);
            }

            return null;
        }

        public void Stop()
        {
            _currentPath = null;
            _currentClip = null;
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
