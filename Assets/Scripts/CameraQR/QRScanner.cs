using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZXing;
using ZXing.Common;
using System.Collections.Generic;

public class QRScanner : MonoBehaviour
{
    public RawImage cameraView;
    public TMP_Text qrText;

    private WebCamTexture camTexture;
    private BarcodeReader reader;
    private float noCardTime = 0f;
    private bool hasStarted;

    void Start()
    {
        Debug.Log("Start wurde aufgerufen");
        hasStarted = true;
        InitializeCamera();
    }

    private void OnEnable()
    {
        // Beim ersten Aktivieren übernimmt Start() die Initialisierung.
        if (hasStarted)
            InitializeCamera();
    }

    private void InitializeCamera()
    {
        if (!isActiveAndEnabled || camTexture != null)
            return;

        if (cameraView == null || qrText == null)
        {
            Debug.LogWarning("QRScanner: Kamera-UI oder QR-Text fehlt.");
            return;
        }

        try
        {
            InitializeCameraInternal();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            ReleaseCamera();
        }
    }

    private void InitializeCameraInternal()
    {

        WebCamDevice[] devices = WebCamTexture.devices;

        Debug.Log("Anzahl Kameras: " + devices.Length);

        if (devices.Length == 0)
        {
            qrText.text = "Keine Kamera gefunden!";
            Debug.LogError("Keine Kamera gefunden!");
            return;
        }

        string cameraName = devices[0].name;

        // Frontkamera auswählen
        foreach (WebCamDevice device in devices)
        {
            if (device.isFrontFacing)
            {
                cameraName = device.name;
                break;
            }
        }

        Debug.Log("Verwendete Kamera: " + cameraName);

        // Kamera mit fester Auflösung starten
        camTexture = new WebCamTexture(cameraName, 1920, 1080);

        cameraView.texture = camTexture;

        cameraView.rectTransform.anchorMin = Vector2.zero;
        cameraView.rectTransform.anchorMax = Vector2.one;
        cameraView.rectTransform.offsetMin = Vector2.zero;
        cameraView.rectTransform.offsetMax = Vector2.zero;

        camTexture.Play();


        //zeigt die Auflösung der Kamera an
        Debug.Log("Auflösung: " + camTexture.width + "x" + camTexture.height);

        Debug.Log("Kamera gestartet");

        reader = new BarcodeReader
        {
            AutoRotate = true,
            Options = new DecodingOptions
            {
                TryHarder = true,
                TryInverted = true,
                PossibleFormats = new List<BarcodeFormat>
                {
                    BarcodeFormat.QR_CODE
                }
            }
        };


    }

    private void ReleaseCamera()
    {
        var texture = camTexture;
        camTexture = null;
        reader = null;

        if (texture == null)
            return;

        if (cameraView != null && cameraView.texture == texture)
            cameraView.texture = null;

        try
        {
            if (texture.isPlaying)
                texture.Stop();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
        finally
        {
            Destroy(texture);
        }
    }

    private void OnDisable()
    {
        ReleaseCamera();
    }

    private void OnDestroy()
    {
        ReleaseCamera();
    }

    void Update()
    {
        // Abhängigkeiten können während der Initialisierung vorübergehend fehlen.
        // Den Frame ohne wiederholte Warnmeldungen überspringen.
        var cardManager = AttackCardManager.Instance;
        if (reader == null || cardManager == null || cameraView == null || qrText == null)
            return;

        if (camTexture == null)
            return;

        if (!camTexture.isPlaying)
            return;

        if (camTexture.width < 100)
            return;

        qrText.text = "Kamera: " +
              camTexture.width + "x" +
              camTexture.height;

        cameraView.rectTransform.localEulerAngles =
            new Vector3(0, 0, -camTexture.videoRotationAngle);

        try
        {
            
            Result result = null;
            // Kamerafehler und Fehler der Kartenverarbeitung nicht als
            // erwartbare Decoder-Ausnahmen behandeln.
            var pixels = camTexture.GetPixels32();
            try
            {
                result = reader.Decode(pixels, camTexture.width, camTexture.height);
            }
            catch (ZXing.ReaderException)
            {
                // Kein lesbarer Code: wie einen Scan ohne Treffer behandeln.
            }

            if (result != null)
{
    noCardTime = 0f;

     Debug.Log("QR erkannt: [" + result.Text + "]");

    qrText.gameObject.SetActive(true);
    qrText.text = "Karte erkannt:\n" + result.Text;

    cardManager.ReceiveCard(result.Text.Trim());
}
else
{
    noCardTime += Time.deltaTime;

    if (noCardTime >= 1.0f)
    {
        cardManager.ResetLastScannedCard();
    }
}
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
    }
}
