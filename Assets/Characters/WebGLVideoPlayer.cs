using UnityEngine;
using UnityEngine.Video;
using System.IO;

public class WebGLVideoPlayer : MonoBehaviour
{
    public string videoFileName = "scene01.mp4";

    private VideoPlayer videoPlayer;

    void Start()
    {
        videoPlayer = GetComponent<VideoPlayer>();

        videoPlayer.source = VideoSource.Url;

        videoPlayer.url = Path.Combine(
            Application.streamingAssetsPath,
            "Vdieo/" + videoFileName
        );

        videoPlayer.Play();
    }
}