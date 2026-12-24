using System;
using System.Threading.Tasks;
using Hytte.Kjeller;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Vinduet der man logger inn på vinsamlingen. Spilleren står stille så lenge det er åpent.
/// Ligger på Skjerm. Ruten er et barn, og skjules når ingen trenger å logge inn.
/// </summary>
public class Innloggingsvindu : MonoBehaviour
{
    [SerializeField] Vinkjeller kjeller;
    [SerializeField] Forsteperson spiller;
    [SerializeField] Hand hand;

    [Header("Ruten")]
    [SerializeField] GameObject rute;
    [SerializeField] GameObject innloggingsdel;
    [SerializeField] GameObject navnedel;
    [SerializeField] InputField epost;
    [SerializeField] InputField passord;
    [SerializeField] InputField navn;
    [SerializeField] Button loggInn;
    [SerializeField] Button glemt;
    [SerializeField] Button prove;
    [SerializeField] Button lagreNavn;
    [SerializeField] Text melding;

    bool venter;

    void Awake()
    {
        loggInn.onClick.AddListener(LoggInn);
        glemt.onClick.AddListener(Glemt);
        prove.onClick.AddListener(() => Kjor(kjeller.BrukProveAsync));
        lagreNavn.onClick.AddListener(LagreNavn);
        kjeller.ModusEndret += Oppdater;
        Oppdater();
    }

    void OnDestroy()
    {
        kjeller.ModusEndret -= Oppdater;
    }

    void Update()
    {
        Keyboard k = Keyboard.current;
        if (!rute.activeSelf || venter || k == null) return;
        if (k.tabKey.wasPressedThisFrame && innloggingsdel.activeSelf) (epost.isFocused ? passord : epost).Select();
        if (!k.enterKey.wasPressedThisFrame && !k.numpadEnterKey.wasPressedThisFrame) return;
        if (navnedel.activeSelf) LagreNavn();
        else if (EventSystem.current.currentSelectedGameObject == epost.gameObject) passord.Select();
        else if (EventSystem.current.currentSelectedGameObject == passord.gameObject) LoggInn();
    }

    void Oppdater()
    {
        bool apen = kjeller.Na == Vinkjeller.Modus.MaLoggeInn;
        rute.SetActive(apen);
        bool klar = kjeller.Na == Vinkjeller.Modus.Delt || kjeller.Na == Vinkjeller.Modus.Prove;
        spiller.enabled = klar;
        hand.enabled = klar;
        if (!apen) return;

        FirebaseInnlogging i = kjeller.Innlogging;
        bool manglerNavn = i != null && i.ErInnlogget;
        innloggingsdel.SetActive(!manglerNavn);
        navnedel.SetActive(manglerNavn);
        loggInn.interactable = glemt.interactable = i != null;
        melding.text = i == null ? "Firebase-oppsettet mangler. Bare prøvevinene kan brukes."
            : manglerNavn ? "Navnet vises i historikken, så familien ser hvem som gjorde hva." : kjeller.Feil;
        (manglerNavn ? navn : epost).Select();
    }

    void LoggInn() => Kjor(async () =>
    {
        await kjeller.Innlogging.LoggInnAsync(epost.text, passord.text);
        passord.text = "";
        if (kjeller.Innlogging.Navn != "") await kjeller.BrukDeltAsync();
        else Oppdater();
    });

    void LagreNavn()
    {
        if (navn.text.Trim() == "") { melding.text = "Skriv inn navnet ditt."; return; }
        Kjor(async () =>
        {
            await kjeller.Innlogging.SettNavnAsync(navn.text);
            await kjeller.BrukDeltAsync();
        });
    }

    void Glemt() => Kjor(async () =>
    {
        await kjeller.Innlogging.GlemtPassordAsync(epost.text);
        melding.text = "Finnes brukeren, får den en e-post om nytt passord.";
    });

    async void Kjor(Func<Task> oppgave)
    {
        if (venter) return;
        venter = true;
        melding.text = "Et øyeblikk …";
        try
        {
            await oppgave();
            if (this != null && melding.text == "Et øyeblikk …") melding.text = "";
        }
        catch (LagringsFeil e)
        {
            if (this != null) melding.text = e.Message;
        }
        finally { venter = false; }
    }
}
