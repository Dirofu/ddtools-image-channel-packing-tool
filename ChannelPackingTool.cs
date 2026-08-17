using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;

public class ChannelPackerWindow : EditorWindow
{
	private Texture2D _redChannel;
	private Texture2D _greenChannel;
	private Texture2D _alphaChannel;

	private bool _deleteSources;

	private string _format;

	private string _separateChar = "_";

	[MenuItem("Tools/DDTools/Image Channel Packing Tool")]
	public static void ShowWindow()
	{
		GetWindow<ChannelPackerWindow>("Channel Packer");
	}

	private void OnGUI()
	{
		GUILayout.Label("Assign Textures for Channels", EditorStyles.largeLabel);
		GUILayout.Label("Assign Textures for Channels", EditorStyles.boldLabel);

		_redChannel = (Texture2D)EditorGUILayout.ObjectField("Red | Metallic", _redChannel, typeof(Texture2D), false);
		_greenChannel = (Texture2D)EditorGUILayout.ObjectField("Green | Occlusion", _greenChannel, typeof(Texture2D), false);
		_alphaChannel = (Texture2D)EditorGUILayout.ObjectField("Alpha | Roughness", _alphaChannel, typeof(Texture2D), false);

		_deleteSources = EditorGUILayout.Toggle("Delete source files", _deleteSources);

		GUILayout.BeginHorizontal();
		EditorGUILayout.LabelField("Separate Char | Only first Symbol | Base: _");
		_separateChar = EditorGUILayout.TextField("", _separateChar, GUILayout.MaxWidth(20));
		GUILayout.EndHorizontal();

		if (GUILayout.Button("Pack and Save"))
		{
			PackAndSave();
		}
	}

	private string GetDefaultDirectoryFromFirstTexture()
	{
		Texture2D[] sources = { _redChannel, _greenChannel, _alphaChannel };
		foreach (var tex in sources)
		{
			if (tex != null)
			{
				string assetPath = AssetDatabase.GetAssetPath(tex);
				if (!string.IsNullOrEmpty(assetPath))
				{
					return Path.GetDirectoryName(assetPath);
				}
			}
		}
		return "Assets/";
	}

	private string GetNameFileByFormat()
	{
		Texture2D[] sources = { _redChannel, _greenChannel, _alphaChannel };
		List<string> textureName = null;

		foreach (var tex in sources)
		{
			if (tex != null)
			{
				textureName = tex.name.Split(_separateChar[0]).ToList();
				break;
			}
		}

		textureName[textureName.Count - 1] = "MaskMap";

		foreach (var name in textureName)
		{
			Debug.Log(name);
		}

		return GetNameTexture(textureName.ToArray());
	}

	private string GetNameTexture(params string[] args)
	{
		_format = "{" + "0" + "}" + _separateChar[0];

		for (int i = 1; i < args.Length - 1; i++)
			_format += "{" + i + "}" + _separateChar[0];

		_format += "{" + (args.Length - 1) + "}";

		return string.Format(_format, args);
	}

	private Texture2D MakeTextureReadable(Texture2D texture)
	{
		if (texture == null || texture.isReadable == true)
			return texture;

		RenderTexture tmp = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
		Graphics.Blit(texture, tmp);
		RenderTexture previous = RenderTexture.active;
		RenderTexture.active = tmp;

		Texture2D readableTex = new Texture2D(texture.width, texture.height, TextureFormat.RGBA32, false);
		readableTex.ReadPixels(new Rect(0, 0, tmp.width, tmp.height), 0, 0);
		readableTex.Apply();

		RenderTexture.active = previous;
		RenderTexture.ReleaseTemporary(tmp);

		return readableTex;
	}

	private void PackAndSave()
	{
		var redChannel = MakeTextureReadable(_redChannel);
		var greenChannel = MakeTextureReadable(_greenChannel);
		var alphaChannel = MakeTextureReadable(_alphaChannel);

		int width = 0;
		int height = 0;

		Texture2D[] textures = { redChannel, greenChannel, alphaChannel };
		foreach (var tex in textures)
		{
			if (tex != null)
			{
				width = tex.width;
				height = tex.height;
				break;
			}
		}

		if (width == 0 || height == 0)
		{
			Debug.LogError("[ChannelPackingTool] At least one texture must be specified!");
			return;
		}

		Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);

		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				float r = redChannel ? redChannel.GetPixel(x, y).r : 0f;
				float g = greenChannel ? greenChannel.GetPixel(x, y).r : 0f;
				float b = 0f;
				float a = alphaChannel ? 1f - alphaChannel.GetPixel(x, y).r : 1f;

				result.SetPixel(x, y, new Color(r, g, b, a));
			}
		}

		result.Apply();

		string path = EditorUtility.SaveFilePanel("Save Packed Texture", GetDefaultDirectoryFromFirstTexture(), GetNameFileByFormat(), "png");

		if (string.IsNullOrEmpty(path) == false)
		{
			File.WriteAllBytes(path, result.EncodeToPNG());
			AssetDatabase.Refresh();

			if (_deleteSources == true)
				DeleteSourceFiles();

			Debug.Log("[ChannelPackingTool] Saved packed texture to: " + path);
		}
	}

	private void DeleteSourceFiles()
	{
		Texture2D[] sources = { _redChannel, _greenChannel, _alphaChannel };

		foreach (var tex in sources)
		{
			if (tex == null)
				continue;

			string assetPath = AssetDatabase.GetAssetPath(tex);

			if (AssetDatabase.DeleteAsset(assetPath) == true)
			{
				Debug.Log($"[ChannelPackingTool] Successful deleted: {assetPath}");
			}
		}

		_redChannel = null;
		_greenChannel = null;
		_alphaChannel = null;
	}
}
