using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using XiaWorld;

namespace ACS_Yoda_Tweaks
{
	public abstract class Mod
	{
		public Mod(bool defaultEnabled)
		{
			Info.Enabled = defaultEnabled;
		}

		public static bool IsYodaMachine => ACS_Yoda_Tweaks.IsYodaMachine;
		public static bool OnSchoolMap => World.Instance.GameMode == g_emGameMode.Normal || World.Instance.GameMode == g_emGameMode.HardCore;

		public static void ShowMessage(string message, string title = null) => Logging.ShowMessage(message);

		private const int LogLength = 20;
		private static Queue<string> Log = new Queue<string>();

		public static void AddLog(string msg, params object[] fmt) => AddLog(string.Format(msg, fmt));
		public static void AddLog(string msg)
		{
			while (Log.Count >= LogLength)
				Log.Dequeue();
			Log.Enqueue(DateTime.Now.ToString("mm:ss") + ": " + msg);
		}

		public static void ShowLog(string msg = "")
		{
			StringBuilder stringBuilder = new StringBuilder();
			foreach (var item in Log.Reverse())
			{
				stringBuilder.AppendLine(item);
			}

			if (!string.IsNullOrEmpty(msg))
			{
				stringBuilder.AppendLine("__________");
				stringBuilder.AppendLine(msg);
			}
			ShowMessage(stringBuilder.ToString());
		}

		public virtual void OnSave()
		{
		}

		public virtual void OnLoad()
		{
		}

		public static void ShowMessage(Exception ex)
		{
			ShowLog(ex.ToString());

			GUIUtility.systemCopyBuffer = ex.ToString();
		}

		public abstract Meta Info { get; }
		public class Meta
		{
			public string Name { get; set; }
			public string Description { get; set; }

			protected bool _enabled;
			public bool Enabled
			{
				get => _enabled;
				set
				{
					var last = _enabled;
					_enabled = value;

					if (last != _enabled)
					{
						OnEnableChanged?.Invoke(this);
					}
				}
			}

			Action<Meta> OnEnableChanged;

			public Meta(string name, string description, bool enabled, Action<Meta> enableToggled)
				: this(name, description, enabled)
			{
				OnEnableChanged = enableToggled;
			}

			public Meta(string name, string description, bool enabled)
			{
				Name = name;
				Description = description;
				Enabled = enabled;
			}

		}
	}
}
