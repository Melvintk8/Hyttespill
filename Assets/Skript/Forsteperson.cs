using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gå rundt i hytta i førsteperson. Det spilleren gjør med hendene, ligger i Hand.
/// Ligger på Spiller sammen med CharacterController. Kameraet er et barn av Spiller.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class Forsteperson : MonoBehaviour
{
    [Header("Koblinger")]
    [SerializeField] Transform kamera;

    [Header("Bevegelse")]
    [SerializeField] float fart = 1.6f;
    [SerializeField] float lopefart = 2.8f;
    [SerializeField] float tyngdekraft = -12f;
    [Tooltip("Høyden på spilleren når C eller Ctrl holdes inne.")]
    [SerializeField] float boydHoyde = 0.95f;

    [Header("Kamera")]
    [SerializeField] float museFolsomhet = 0.08f;
    [SerializeField] float stikkeFolsomhet = 120f;

    // Settes av Beroring på telefon og nettbrett
    public Vector2 BeroringGa { get; set; }
    /// <summary>Grader å snu seg. Nullstilles når det er brukt.</summary>
    public Vector2 BeroringSe { get; set; }
    public bool BeroringBoy { get; set; }

    CharacterController kropp;
    InputAction ga, seMus, seStikke, lop, boy, frigjor;
    float vinkelOpp;
    float fallfart;
    float staHoyde, oyeHoyde;

    void Awake()
    {
        kropp = GetComponent<CharacterController>();
        staHoyde = kropp.height;
        oyeHoyde = kamera.localPosition.y;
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

        boy = new InputAction("Boy", InputActionType.Button, "<Keyboard>/c");
        if (!Nettleser.Aktiv) boy.AddBinding("<Keyboard>/leftCtrl");       // Ctrl + W lukker fanen i en nettleser
        boy.AddBinding("<Gamepad>/buttonEast");

        frigjor = new InputAction("Frigjor", InputActionType.Button, "<Keyboard>/escape");
    }

    void OnEnable()
    {
        foreach (var a in new[] { ga, seMus, seStikke, lop, boy, frigjor }) a.Enable();
        LasMus(true);
    }

    void OnDisable()
    {
        foreach (var a in new[] { ga, seMus, seStikke, lop, boy, frigjor }) a.Disable();
        LasMus(false);
        BeroringGa = BeroringSe = Vector2.zero;
    }

    void OnDestroy()
    {
        foreach (var a in new[] { ga, seMus, seStikke, lop, boy, frigjor }) a.Dispose();
    }

    void Update()
    {
        if (frigjor.WasPressedThisFrame()) LasMus(false);

        // Første klikk etter Esc låser musa igjen
        bool museklikk = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (museklikk && !Beroring.Aktiv && Cursor.lockState != CursorLockMode.Locked)
        {
            LasMus(true);
            return;
        }

        Se();
        Boy();
        Ga();
    }

    void Se()
    {
        Vector2 d = seStikke.ReadValue<Vector2>() * (stikkeFolsomhet * Time.deltaTime);
        if (Cursor.lockState == CursorLockMode.Locked) d += seMus.ReadValue<Vector2>() * museFolsomhet;

        d += BeroringSe;
        BeroringSe = Vector2.zero;

        transform.Rotate(0f, d.x, 0f);
        vinkelOpp = Mathf.Clamp(vinkelOpp - d.y, -85f, 85f);
        kamera.localRotation = Quaternion.Euler(vinkelOpp, 0f, 0f);
    }

    void Ga()
    {
        Vector2 inn = Vector2.ClampMagnitude(ga.ReadValue<Vector2>() + BeroringGa, 1f);
        Vector3 retning = transform.right * inn.x + transform.forward * inn.y;

        fallfart = kropp.isGrounded ? -1f : fallfart + tyngdekraft * Time.deltaTime;
        Vector3 steg = retning * (lop.IsPressed() ? lopefart : fart) + Vector3.up * fallfart;
        kropp.Move(steg * Time.deltaTime);
    }

    /// <summary>Bøyer spilleren ned mens knappen holdes. Under skråtaket reiser spilleren seg først når det er plass.</summary>
    void Boy()
    {
        bool ned = boy.IsPressed() || BeroringBoy || (kropp.height < staHoyde - 0.01f && TaketErForLavt());
        float mal = ned ? boydHoyde : staHoyde;
        if (Mathf.Approximately(kropp.height, mal)) return;

        kropp.height = Mathf.MoveTowards(kropp.height, mal, 3f * Time.deltaTime);
        kropp.center = Vector3.up * (kropp.height / 2f + kropp.skinWidth);
        kamera.localPosition = Vector3.up * (kropp.height - staHoyde + oyeHoyde);
    }

    bool TaketErForLavt()
    {
        float r = kropp.radius;
        Vector3 fra = transform.position + Vector3.up * (kropp.height - r);
        return Physics.SphereCast(fra, r * 0.95f, Vector3.up, out _, staHoyde - kropp.height + kropp.skinWidth,
                                  Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }

    static void LasMus(bool las)
    {
        if (Beroring.Aktiv) return;
        Cursor.lockState = las ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !las;
    }
}
