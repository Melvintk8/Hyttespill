using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Hytte.Kjeller
{
    public class Nettsvar
    {
        /// <summary>HTTP-koden, eller 0 når det ikke kom noe svar.</summary>
        public int kode;
        public string tekst = "";

        public bool Ok => kode >= 200 && kode < 300;
    }

    /// <summary>Sender forespørsler over nettet. Testene har sin egen utgave.</summary>
    public interface INett
    {
        Task<Nettsvar> SendAsync(string metode, string adresse, string kropp = null, string token = null, string innhold = "application/json");
    }

    /// <summary>Virker likt på Mac, Windows og iPhone. Må kalles fra hovedtråden.</summary>
    public class UnityNett : INett
    {
        const int Tidsgrense = 20;

        public async Task<Nettsvar> SendAsync(string metode, string adresse, string kropp = null, string token = null, string innhold = "application/json")
        {
            using (var f = new UnityWebRequest(adresse, metode))
            {
                f.timeout = Tidsgrense;
                f.downloadHandler = new DownloadHandlerBuffer();
                if (kropp != null)
                {
                    f.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(kropp));
                    f.SetRequestHeader("Content-Type", innhold);
                }
                if (token != null) f.SetRequestHeader("Authorization", "Bearer " + token);

                var ferdig = new TaskCompletionSource<bool>();
                f.SendWebRequest().completed += _ => ferdig.TrySetResult(true);
                await ferdig.Task;

                bool svarte = f.result == UnityWebRequest.Result.Success || f.result == UnityWebRequest.Result.ProtocolError;
                return new Nettsvar { kode = svarte ? (int)f.responseCode : 0, tekst = f.downloadHandler.text ?? "" };
            }
        }
    }

    /// <summary>Hvilket Firebase-prosjekt spillet bruker. Ligger i Assets/Resources/firebase.json, utenfor git.</summary>
    [Serializable]
    public class FirebaseOppsett
    {
        public string prosjektId = "";
        public string apiNokkel = "";

        /// <summary>Null når filen mangler eller ikke er fylt ut.</summary>
        public static FirebaseOppsett Les()
        {
            var fil = Resources.Load<TextAsset>("firebase");
            if (fil == null) return null;
            try
            {
                var o = JsonUtility.FromJson<FirebaseOppsett>(fil.text);
                return string.IsNullOrEmpty(o?.prosjektId) || string.IsNullOrEmpty(o.apiNokkel) ? null : o;
            }
            catch (ArgumentException) { return null; }
        }
    }
}
