using System.Collections.Generic;
using System.Threading.Tasks;

namespace Hytte.Kjeller
{
    /// <summary>
    /// Slipper inn én om gangen, i rekkefølge. Brukes i stedet for SemaphoreSlim, som vekker
    /// de ventende fra en bakgrunnstråd. Det finnes ikke i nettleseren, og da ville lagringen stoppet.
    /// </summary>
    public class Ko
    {
        readonly Queue<TaskCompletionSource<bool>> venter = new Queue<TaskCompletionSource<bool>>();
        bool opptatt;

        public Task VentAsync()
        {
            lock (venter)
            {
                if (!opptatt)
                {
                    opptatt = true;
                    return Task.CompletedTask;
                }
                var t = new TaskCompletionSource<bool>();
                venter.Enqueue(t);
                return t.Task;
            }
        }

        public void Slipp()
        {
            TaskCompletionSource<bool> neste = null;
            lock (venter)
            {
                if (venter.Count > 0) neste = venter.Dequeue();
                else opptatt = false;
            }
            neste?.SetResult(true);
        }
    }
}
