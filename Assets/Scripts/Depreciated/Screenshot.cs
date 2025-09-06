using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Screenshot : MonoBehaviour
{
    [SerializeField] string path;
    [SerializeField] [Range(1,5)]int size = 1;

    private void Update()
    {

        if (Input.GetKeyDown(KeyCode.K)){
            path += "screenshot ";
            path += System.Guid.NewGuid().ToString() + ".png";

            ScreenCapture.CaptureScreenshot(path, size);
        }
    }
}
