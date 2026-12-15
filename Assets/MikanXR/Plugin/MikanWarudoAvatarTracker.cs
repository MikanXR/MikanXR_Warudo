using System;
using System.Collections.Generic;
using MikanXR.Unity;
using UnityEngine;
using Warudo.Core;
using Warudo.Core.Scenes;
using Warudo.Plugins.Core.Assets.Character;

namespace MikanXR.Warudo
{
	// Marks the characters of the opened scene for the client's avatar recorder. Each character
	// gets a MikanRecordableAvatar on its main transform, the object the model loader made as the
	// model's root, so the transforms under it are the model's own nodes and their poses are
	// relative to the model. The two objects Warudo puts above it carry the character's placement
	// and scale, which the recorder reads as the avatar's root transform.
	//
	// A character that loads another model gets a new main transform, and the old one is destroyed
	// with its component. A disabled character has an inactive object, which takes the component
	// out of a recording by itself. So a sweep that looks for a main transform with no component
	// follows every change.
	public class MikanWarudoAvatarTracker
	{
		private const string k_characterScheme = "character";
		private const string k_localFilesAuthority = "data";
		private const string k_vrmExtension = ".vrm";

		private readonly HashSet<Transform> _mainTransforms = new HashSet<Transform>();
		private readonly List<MikanRecordableAvatar> _avatars = new List<MikanRecordableAvatar>();

		public void Sweep()
		{
			_mainTransforms.Clear();
			_avatars.RemoveAll(avatar => avatar == null);

			Scene scene = Context.OpenedScene;
			if (scene != null)
			{
				foreach (CharacterAsset character in scene.GetAssets<CharacterAsset>())
				{
					Transform mainTransform = character.MainTransform;
					if (mainTransform == null)
					{
						continue;
					}

					_mainTransforms.Add(mainTransform);

					MikanRecordableAvatar avatar = mainTransform.GetComponent<MikanRecordableAvatar>();
					if (avatar == null)
					{
						avatar = AddAvatar(character, mainTransform);
					}

					// Warudo names every main transform "Root", so the asset's name tells the characters apart
					avatar.AvatarName = character.Name;
				}
			}

			RemoveStrays();
		}

		// Warudo animates a character through a copy of its main transform, and a copy made after
		// the component was added carries one too. That copy would record as a second avatar.
		public void RemoveStrays()
		{
			IReadOnlyList<MikanRecordableAvatar> enabledAvatars = MikanRecordableAvatar.EnabledAvatars;
			for (int index = enabledAvatars.Count - 1; index >= 0; --index)
			{
				MikanRecordableAvatar avatar = enabledAvatars[index];
				if (avatar != null && !_mainTransforms.Contains(avatar.transform))
				{
					// Disabling takes it out of the enabled set now, where Destroy waits for the end of the frame
					avatar.enabled = false;
					UnityEngine.Object.Destroy(avatar);
				}
			}
		}

		public void Clear()
		{
			foreach (MikanRecordableAvatar avatar in _avatars)
			{
				if (avatar != null)
				{
					avatar.enabled = false;
					UnityEngine.Object.Destroy(avatar);
				}
			}

			_avatars.Clear();
			_mainTransforms.Clear();
		}

		private MikanRecordableAvatar AddAvatar(CharacterAsset character, Transform mainTransform)
		{
			MikanRecordableAvatar avatar = mainTransform.gameObject.AddComponent<MikanRecordableAvatar>();
			_avatars.Add(avatar);

			string modelPath = ResolveModelPath(character.Source);
			avatar.AvatarName = character.Name;
			avatar.ModelPath = modelPath;
			avatar.RefreshStructureIfChanged();

			string model = modelPath.Length > 0 ? modelPath : $"no model file ({character.Source})";
			Debug.Log($"[MikanXR] character '{character.Name}' records {avatar.JointCount} joints and {avatar.MorphTargetNames.Count} morph targets, model: {model}");

			return avatar;
		}

		// A character picked from Warudo's Characters folder has a source such as
		// character://data/Characters/Name.vrm, which Warudo's own resolver turns into a file path the
		// same way. Only a .vrm there is a model file a renderer can read: a character mod and a
		// workshop character give no path, and record with no model.
		private static string ResolveModelPath(string source)
		{
			if (string.IsNullOrEmpty(source) || !Uri.TryCreate(source, UriKind.Absolute, out Uri uri))
			{
				return "";
			}

			if (uri.Scheme != k_characterScheme || uri.Authority != k_localFilesAuthority)
			{
				return "";
			}

			string relativePath = uri.LocalPath.TrimStart('/');
			if (!relativePath.EndsWith(k_vrmExtension, StringComparison.OrdinalIgnoreCase))
			{
				return "";
			}

			return Context.PersistentDataManager.GetFullPath(relativePath);
		}
	}
}
