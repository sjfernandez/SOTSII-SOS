using Kerberos.Sots.Engine;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Kerberos.Sots.Console
{
	// Developer tool behind the "profile" console command. Looks at what a thread is running every few
	// milliseconds and writes the call stacks it saw, with counts, one per line: outer;inner;innermost count
	internal class Profiler
	{
		private const int SampleInterval = 25;
		private const int WriteInterval = 10000;
		private const int StuckTimeout = 250;
		private readonly Dictionary<string, int> _stacks = new Dictionary<string, int>();
		private readonly AutoResetEvent _suspended = new AutoResetEvent(false);
		private readonly AutoResetEvent _resumed = new AutoResetEvent(false);
		private readonly Thread _target;
		private readonly string _filename;
		private volatile bool _running;

		public Profiler(Thread target, string filename)
		{
			this._target = target;
			this._filename = filename;
		}

		public void Start()
		{
			this._running = true;
			this.StartThread(new ThreadStart(this.Sample));
			this.StartThread(new ThreadStart(this.Watch));
		}

		public void Stop()
		{
			this._running = false;
		}

		private void StartThread(ThreadStart start)
		{
			Thread thread = new Thread(start);
			thread.IsBackground = true;
			thread.Priority = ThreadPriority.AboveNormal;
			thread.Start();
		}

#pragma warning disable 612, 618
		// Reading a stopped thread's stack can hang if it was stopped while holding a lock the runtime needs.
		// Letting it run again clears that.
		private void Watch()
		{
			while (this._running)
			{
				if (!this._suspended.WaitOne(1000) || this._resumed.WaitOne(Profiler.StuckTimeout))
					continue;
				this.Resume();
				this._resumed.WaitOne();
			}
		}

		private void Resume()
		{
			try
			{
				this._target.Resume();
			}
			catch (ThreadStateException)
			{
				// Already running.
			}
		}

		private void Sample()
		{
			Stopwatch sinceWrite = Stopwatch.StartNew();
			while (this._running && this._target.IsAlive)
			{
				Thread.Sleep(Profiler.SampleInterval);
				StackTrace stackTrace = null;
				this._suspended.Set();
				try
				{
					this._target.Suspend();
					stackTrace = new StackTrace(this._target, false);
				}
				catch (ThreadStateException)
				{
					// Not stopped, or let go by the watcher. Skip this one.
				}
				finally
				{
					this.Resume();
					this._resumed.Set();
				}
				if (stackTrace != null)
					this.Add(stackTrace);
				if (sinceWrite.ElapsedMilliseconds >= Profiler.WriteInterval)
				{
					this.Write();
					sinceWrite = Stopwatch.StartNew();
				}
			}
			this.Write();
		}
#pragma warning restore 612, 618

		private void Add(StackTrace stackTrace)
		{
			StringBuilder stringBuilder = new StringBuilder();
			for (int index = stackTrace.FrameCount - 1; index >= 0; --index)
			{
				MethodBase method = stackTrace.GetFrame(index).GetMethod();
				if (method == null)
					continue;
				if (stringBuilder.Length > 0)
					stringBuilder.Append(';');
				if (method.DeclaringType != null)
					stringBuilder.Append(method.DeclaringType.Name).Append('.');
				stringBuilder.Append(method.Name);
			}
			string key = stringBuilder.ToString();
			int count;
			this._stacks.TryGetValue(key, out count);
			this._stacks[key] = count + 1;
		}

		private void Write()
		{
			try
			{
				File.WriteAllLines(this._filename, this._stacks.OrderByDescending<KeyValuePair<string, int>, int>((Func<KeyValuePair<string, int>, int>)(x => x.Value)).Select<KeyValuePair<string, int>, string>((Func<KeyValuePair<string, int>, string>)(x => x.Key + " " + (object)x.Value)).ToArray<string>());
			}
			catch (IOException ex)
			{
				App.Log.Warn("Couldn't write the profile: " + ex.Message, "con");
			}
		}
	}
}
