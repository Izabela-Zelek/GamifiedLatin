using System.Diagnostics;
using System.IO;
using UnityEngine;
//Starts python server upon game start
public class Run_Python : MonoBehaviour
{
    private Process pythonProcess;

    void Start()
    {
        StartPythonServer();
    }

    void OnApplicationQuit()
    {
        if (pythonProcess != null && !pythonProcess.HasExited)
        {
            pythonProcess.Kill();
        }
    }

    void StartPythonServer()
    {
        ProcessStartInfo psi = new ProcessStartInfo();

        //For demo purposes - hard coded in location of specific python env containing needed scripts
        psi.FileName = @"C:\Users\viole\latin-env\Scripts\python.exe";

        //For demo purposes - hard coded in location of model loading script
        psi.Arguments = "\"M:\\Unity\\Sacred Grove\\Assets\\Scripts\\LatinAnalysis.py\"";

        psi.UseShellExecute = false;
        psi.CreateNoWindow = true;
        psi.RedirectStandardOutput = true;
        psi.RedirectStandardError = true;

        pythonProcess = new Process();
        pythonProcess.StartInfo = psi;

        //Normal flask popups were being triggered as errors in the Unity console
        //Ensures game doesn't stop
        pythonProcess.OutputDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                if (e.Data.Contains("WARNING: This is a development server") ||
                    e.Data.Contains("Running on http://127.0.0.1:5000") ||
                    e.Data.Contains("Running on all addresses (0.0.0.0)") ||
                    e.Data.Contains("Running on http://192.168.1.13:5000") ||
                    e.Data.Contains("Press CTRL+C to quit"))
                {
                    return;
                }

                if (e.Data.Contains("POST /predict HTTP/1.1\" 200"))
                {
                    UnityEngine.Debug.Log("Python: Successfully processed the request.");
                }
                else
                {
                    UnityEngine.Debug.Log("Python Output: " + e.Data);
                }
            }
        };

        pythonProcess.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                if (e.Data.Contains("WARNING: This is a development server") ||
                    e.Data.Contains("Running on http://127.0.0.1:5000") ||
                    e.Data.Contains("Running on all addresses (0.0.0.0)") ||
                    e.Data.Contains("Running on http://192.168.1.13:5000") ||
                    e.Data.Contains("Press CTRL+C to quit"))
                {
                    return;
                }

                if (e.Data.Contains("POST /predict HTTP/1.1\" 200"))
                {
                    UnityEngine.Debug.Log("Python: Successfully processed the request.");
                }
                else
                {
                    UnityEngine.Debug.LogError("Python Error: " + e.Data);
                }
            }
        };

        UnityEngine.Debug.Log("Starting Python server...");
        pythonProcess.Start();
        UnityEngine.Debug.Log("Python server started.");
        pythonProcess.BeginOutputReadLine();
        pythonProcess.BeginErrorReadLine();
    }

} 
