using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Gå rundt i hytta i førsteperson og bruk ting med E eller venstre museknapp.
/// Ligger på Spiller sammen med CharacterController. Kameraet er et barn av Spiller.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class Forsteperson : MonoBehaviour
{
    [Header("Koblinger")]
    [SerializeField] Transform kamera;
    [SerializeField] Text hint;

    [Header("Bevegelse")]
    [SerializeField] float fart = 1.6f;
    [SerializeField] float lopefart = 2.8f;
    [SerializeField] float tyngdekraft = -12f;

    [Header("Kamera")]
    [SerializeField] float museFolsomhet = 0.08f;
    [SerializeField] float stikkeFolsomhet = 120f;

    [Header("Bruk ting")]
    [SerializeField] float rekkevidde = 1.8f;

    CharacterController kropp;
    InputAction ga, seMus, seStikke, lop, bruk, frigjor;
    float vinkelOpp;
    float fallfart;

    void Awake()
    {
        kropp = GetComponent<CharacterController>();
        gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");     // ellers treffer siktet egen kropp

        ga = new InputAction("Ga", InputActionType.Value);
        ga.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        ga.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        ga.AddBinding("<Gamepad>/leftStick");

        seMus = new InputAction("SeMus", InputActionType.Value, "<Mouse>/delta");
        seStikke = new InputAction("SeStikke", InputActionType.Value, "<Gamepad>/rightStick");

        lop = new InputAction("Lop", InputActionType.Button, "<Keyboard>/leftShift");
        lop.AddBinding("<Gamepad>/leftStickPress");

        bruk = new InputAction("Bruk", InputActionType.Button, "<Keyboard>/e");
        bruk.AddBinding("<Mouse>/leftButton");
        bruk.AddBinding("<Gamepad>/buttonSouth");

        frigjor = new InputAction("Frigjor", InputActionType.Button, "<Keyboard>/escape");
    }

    void OnEnable()
    {
        foreach (var a in new[] { ga, seMus, seStikke, lop, bruk, frigjor }) a.Enable();
        LasMus(true);
    }

    void OnDisable()
    {
        foreach (var a in new[] { ga, seMus, seStikke, lop, bruk, frigjor }) a.Disable();
        LasMus(false);
    }

    void OnDestroy()
    {
        foreach (var a in new[] { ga, seMus, seStikke, lop, bruk, frigjor }) a.Dispose();
    }

    void Update()
    {
        if (frigjor.WasPressedThisFrame()) LasMus(false);

        // Første klikk etter Esc låser musa igjen, uten å åpne noe
        bool museklikk = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (museklikk && Cursor.lockState != CursorLockMode.Locked)
        {
            LasMus(true);
            return;
        }

        Se();
        Ga();
        Bruk();
    }

    void Se()
    {
        Vector2 d = seStikke.ReadValue<Vector2>() * (stikkeFolsomhet * Time.deltaTime);
        if (Cursor.lockState == CursorLockMode.Locked) d += seMus.ReadValue<Vector2>() * museFolsomhet;

        transform.Rotate(0f, d.x, 0f);
        vinkelOpp = Mathf.Clamp(vinkelOpp - d.y, -85f, 85f);
        kamera.localRotation = Quaternion.Euler(vinkelOpp, 0f, 0f);
    }

    void Ga()
    {
        Vector2 inn = Vector2.ClampMagnitude(ga.ReadValue<Vector2>(), 1f);
        Vector3 retning = transform.right * inn.x + transform.forward * inn.y;

        fallfart = kropp.isGrounded ? -1f : fallfart + tyngdekraft * Time.deltaTime;
        Vector3 steg = retning * (lop.IsPressed() ? lopefart : fart) + Vector3.up * fallfart;
        kropp.Move(steg * Time.deltaTime);
    }

    void Bruk()
    {
        Skapdor dor = null;
        if (Physics.Raycast(kamera.position, kamera.forward, out RaycastHit treff, rekkevidde,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            dor = treff.collider.GetComponentInParent<Skapdor>();
        }

        if (hint != null) hint.text = dor == null ? "" : dor.ErApen ? "E  Lukk vinskapet" : "E  Åpne vinskapet";
        if (dor != null && bruk.WasPressedThisFrame()) dor.Veksle();
    }

    static void LasMus(bool las)
    {
        Cursor.lockState = las ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !las;
    }
}
