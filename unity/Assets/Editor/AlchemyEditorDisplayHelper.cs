using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace AlchemyForest.Editor
{
    [InitializeOnLoad]
    public static class AlchemyEditorDisplayHelper
    {
        static AlchemyEditorDisplayHelper()
        {
            EditorApplication.delayCall += ApplyNativeHdGameView;
        }

        [MenuItem("AlchemyForest/Enable Native HD Game View")]
        public static void ApplyNativeHdGameView()
        {
            try
            {
                Type gvType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
                if (gvType == null) return;
                UnityEngine.Object[] views = Resources.FindObjectsOfTypeAll(gvType);
                PropertyInfo lowResProp = gvType.GetProperty("lowResolutionForAspectRatios", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                FieldInfo lowResField = gvType.GetField("m_LowResolutionForAspectRatios", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo repaintMethod = gvType.GetMethod("Repaint", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                foreach (UnityEngine.Object v in views)
                {
                    if (v == null) continue;
                    if (lowResProp != null && lowResProp.CanWrite)
                    {
                        lowResProp.SetValue(v, false);
                    }
                    else if (lowResField != null)
                    {
                        lowResField.SetValue(v, false);
                    }
                    repaintMethod?.Invoke(v, null);
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
