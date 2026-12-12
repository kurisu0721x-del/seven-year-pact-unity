using UnityEditor;
using UnityEngine;

namespace SevenYearPact.EditorTools
{
    public static class CloudBuildScript
    {
        // Unity Build Automation 的 Pre-Export 入口：搭场景+配参数，导出交给 UBA
        public static void PreExport()
        {
            SevenYearPactSetup.SetupMainScene();
            SevenYearPactSetup.ConfigureAndroid120Hz();
            AssetDatabase.SaveAssets();
            Debug.Log("PreExport done.");
        }
    }
}
