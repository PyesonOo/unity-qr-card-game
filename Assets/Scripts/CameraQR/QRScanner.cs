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

    // Presentation cache only; decoding always uses the original camera pixels.
    private WebCamTexture layoutTexture;
    private RectTransform layoutImage;
    private RectTransform layoutViewport;
    private Vector2 layoutViewportSize;
    private int layoutWidth;
    private int layoutHeight;
    private int layoutRotation;
    private bool layoutMirrored;
    private bool hasCameraFrame;
    private bool hasCameraLayout;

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

    private void LateUpdate()
    {
        UpdateCameraPresentation();
    }

    private void UpdateCameraPresentation()
    {
        if (camTexture == null || cameraView == null || !camTexture.isPlaying)
            return;

        if (layoutTexture != camTexture)
        {
            layoutTexture = camTexture;
            hasCameraFrame = false;
            hasCameraLayout = false;
        }

        // Some Android devices initially report a placeholder size (e.g. 16x16).
        // Wait for real image data before using dimensions or orientation metadata.
        int width = camTexture.width;
        int height = camTexture.height;
        if (width <= 16 || height <= 16)
            return;
        if (!hasCameraFrame && !camTexture.didUpdateThisFrame)
            return;
        hasCameraFrame = true;

        RectTransform image = cameraView.rectTransform;
        RectTransform viewport = image.parent as RectTransform;
        if (viewport == null)
            return;

        Vector2 viewportSize = viewport.rect.size;
        if (viewportSize.x <= 0f || viewportSize.y <= 0f)
            return;

        int rotation = ((camTexture.videoRotationAngle % 360) + 360) % 360;
        bool mirrored = camTexture.videoVerticallyMirrored;
        if (hasCameraLayout && layoutImage == image && layoutViewport == viewport &&
            layoutViewportSize.Equals(viewportSize) && layoutWidth == width &&
            layoutHeight == height && layoutRotation == rotation && layoutMirrored == mirrored)
            return;

        // Fit the rotated bounding box. At 90/270 degrees width and height swap.
        float radians = rotation * Mathf.Deg2Rad;
        float cos = Mathf.Abs(Mathf.Cos(radians));
        float sin = Mathf.Abs(Mathf.Sin(radians));
        float rotatedWidth = width * cos + height * sin;
        float rotatedHeight = width * sin + height * cos;
        float scale = Mathf.Min(viewportSize.x / rotatedWidth, viewportSize.y / rotatedHeight);

        image.anchorMin = new Vector2(0.5f, 0.5f);
        image.anchorMax = new Vector2(0.5f, 0.5f);
        image.pivot = new Vector2(0.5f, 0.5f);
        image.anchoredPosition3D = Vector3.zero;
        image.localScale = Vector3.one;
        image.localEulerAngles = new Vector3(0f, 0f, -rotation);
        image.sizeDelta = new Vector2(width * scale, height * scale);

        // Flip texture coordinates before rotation, without touching decoder input.
        cameraView.uvRect = mirrored ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);

        layoutImage = image;
        layoutViewport = viewport;
        layoutViewportSize = viewportSize;
        layoutWidth = width;
        layoutHeight = height;
        layoutRotation = rotation;
        layoutMirrored = mirrored;
        hasCameraLayout = true;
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
