using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Ferramenta de Editor e CLI para validar, configurar e gerar builds (.aab e .apk)
/// prontos para publicação no Google Play.
/// </summary>
public class GooglePlayBuildTool : EditorWindow
{
    private const string PrefOutputDir = "GooglePlayBuildTool_OutputDir";
    private const string PrefAutoIncrement = "GooglePlayBuildTool_AutoIncrement";

    private Vector2 scrollPos;
    private string outputDir = "Builds/Android";
    private bool autoIncrementVersionCode = true;
    private bool developmentTestApk = false;
    private string lastBuildLog = "";
    private MessageType lastBuildMessageType = MessageType.None;

    [MenuItem("Build/Google Play Build Tool")]
    public static void ShowWindow()
    {
        var window = GetWindow<GooglePlayBuildTool>("Google Play Build");
        window.minSize = new Vector2(500, 620);
    }

    private void OnEnable()
    {
        outputDir = EditorPrefs.GetString(PrefOutputDir, "Builds/Android");
        autoIncrementVersionCode = EditorPrefs.GetBool(PrefAutoIncrement, true);
    }

    private void OnDisable()
    {
        EditorPrefs.SetString(PrefOutputDir, outputDir);
        EditorPrefs.SetBool(PrefAutoIncrement, autoIncrementVersionCode);
    }

    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

        DrawHeader();
        EditorGUILayout.Space(8);

        DrawChecklist();
        EditorGUILayout.Space(8);

        DrawVersioningSection();
        EditorGUILayout.Space(8);

        DrawKeystoreSection();
        EditorGUILayout.Space(8);

        DrawBuildOptionsSection();
        EditorGUILayout.Space(8);

        DrawScenesSection();
        EditorGUILayout.Space(12);

        DrawBuildButtons();
        EditorGUILayout.Space(8);

        if (!string.IsNullOrEmpty(lastBuildLog))
        {
            EditorGUILayout.HelpBox(lastBuildLog, lastBuildMessageType);
        }

        EditorGUILayout.EndScrollView();
    }

    private void DrawHeader()
    {
        EditorGUILayout.LabelField("Google Play Build Tool", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Valida os requisitos obrigatórios da Google Play Store (AAB, IL2CPP, ARM64, Keystore, Símbolos) " +
            "e gera o pacote final em Builds/Android.",
            MessageType.Info);

        if (GUILayout.Button("Aplicar Configurações Recomendadas (Google Play)", GUILayout.Height(28)))
        {
            ApplyRecommendedSettings();
        }
    }

    private void DrawChecklist()
    {
        EditorGUILayout.LabelField("Checklist de Validação", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            bool isAndroid = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
            DrawCheckRow(
                "Plataforma ativa: Android",
                isAndroid,
                isAndroid ? "OK" : $"Atual: {EditorUserBuildSettings.activeBuildTarget}",
                isAndroid ? null : () => EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android),
                "Trocar"
            );

            bool isAab = EditorUserBuildSettings.buildAppBundle;
            DrawCheckRow(
                "App Bundle (.aab) ativado",
                isAab,
                isAab ? "OK" : "Desativado (gera .apk)",
                isAab ? null : () => EditorUserBuildSettings.buildAppBundle = true,
                "Ativar"
            );

            var backend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
            bool isIl2Cpp = backend == ScriptingImplementation.IL2CPP;
            DrawCheckRow(
                "Scripting Backend: IL2CPP",
                isIl2Cpp,
                isIl2Cpp ? "OK" : $"Atual: {backend}",
                isIl2Cpp ? null : () => PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP),
                "Usar IL2CPP"
            );

            var arch = PlayerSettings.Android.targetArchitectures;
            bool hasArm64 = (arch & AndroidArchitecture.ARM64) != 0;
            DrawCheckRow(
                "Arquitetura 64-bit (ARM64)",
                hasArm64,
                hasArm64 ? arch.ToString() : "ARM64 desativado (obrigatório no Google Play)",
                hasArm64 ? null : () => PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64,
                "Ativar ARM64"
            );

            int targetSdk = (int)PlayerSettings.Android.targetSdkVersion;
            bool targetSdkExplicitHigh = targetSdk == 0 || targetSdk >= 34;
            string sdkLabel = targetSdk == 0 ? "Automático (mais recente instalado)" : $"API {targetSdk}";
            DrawCheckRow(
                "Target API Level (recomendado 34+)",
                targetSdkExplicitHigh,
                sdkLabel,
                null,
                null
            );

            bool keystoreValid = ValidateKeystore(out string keystoreMsg);
            DrawCheckRow("Keystore configurada", keystoreValid, keystoreMsg, null, null);

            var enabledScenes = GetEnabledScenes();
            bool hasScenes = enabledScenes.Length > 0;
            DrawCheckRow(
                "Cenas habilitadas no Build",
                hasScenes,
                hasScenes ? $"{enabledScenes.Length} cena(s)" : "Nenhuma cena habilitada!",
                null,
                null
            );
        }
    }

    private void DrawCheckRow(string label, bool ok, string detail, Action fixAction, string fixButtonText)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            var prevColor = GUI.color;
            GUI.color = ok ? new Color(0.45f, 0.9f, 0.45f) : new Color(1f, 0.65f, 0.35f);
            GUILayout.Label(ok ? "[OK]" : "[!]", EditorStyles.boldLabel, GUILayout.Width(34));
            GUI.color = prevColor;

            GUILayout.Label(label, GUILayout.Width(210));
            GUILayout.Label(detail, EditorStyles.miniLabel);

            if (fixAction != null && !string.IsNullOrEmpty(fixButtonText))
            {
                if (GUILayout.Button(fixButtonText, GUILayout.Width(95)))
                {
                    fixAction.Invoke();
                }
            }
        }
    }

    private void DrawVersioningSection()
    {
        EditorGUILayout.LabelField("Identificação e Versão", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorGUILayout.LabelField("Product Name", PlayerSettings.productName);

            string currentId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            string newId = EditorGUILayout.TextField("Package Name", currentId);
            if (newId != currentId)
            {
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, newId);
            }

            string newVersion = EditorGUILayout.TextField("Version (ex: 1.10)", PlayerSettings.bundleVersion);
            if (newVersion != PlayerSettings.bundleVersion)
            {
                PlayerSettings.bundleVersion = newVersion;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                int newCode = EditorGUILayout.IntField("Bundle Version Code", PlayerSettings.Android.bundleVersionCode);
                if (newCode != PlayerSettings.Android.bundleVersionCode && newCode >= 1)
                {
                    PlayerSettings.Android.bundleVersionCode = newCode;
                }

                if (GUILayout.Button("+1", GUILayout.Width(40)))
                {
                    PlayerSettings.Android.bundleVersionCode += 1;
                }
            }

            autoIncrementVersionCode = EditorGUILayout.ToggleLeft(
                "Auto-incrementar Bundle Version Code ao gerar Build (.aab)",
                autoIncrementVersionCode
            );

            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)EditorGUILayout.EnumPopup(
                "Minimum API Level",
                PlayerSettings.Android.minSdkVersion
            );

            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)EditorGUILayout.EnumPopup(
                "Target API Level",
                PlayerSettings.Android.targetSdkVersion
            );
        }
    }

    private void DrawKeystoreSection()
    {
        EditorGUILayout.LabelField("Assinatura (Keystore)", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            PlayerSettings.Android.useCustomKeystore = EditorGUILayout.Toggle(
                "Usar Keystore Customizada",
                PlayerSettings.Android.useCustomKeystore
            );

            using (new EditorGUI.DisabledScope(!PlayerSettings.Android.useCustomKeystore))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    PlayerSettings.Android.keystoreName = EditorGUILayout.TextField(
                        "Keystore Path",
                        PlayerSettings.Android.keystoreName
                    );
                    if (GUILayout.Button("Procurar...", GUILayout.Width(85)))
                    {
                        string selected = EditorUtility.OpenFilePanel("Selecionar Keystore", Application.dataPath + "/..", "keystore,jks");
                        if (!string.IsNullOrEmpty(selected))
                        {
                            PlayerSettings.Android.keystoreName = MakeRelativeToProjectIfInside(selected);
                        }
                    }
                }

                PlayerSettings.Android.keystorePass = EditorGUILayout.PasswordField(
                    "Keystore Password",
                    PlayerSettings.Android.keystorePass
                );

                PlayerSettings.Android.keyaliasName = EditorGUILayout.TextField(
                    "Key Alias",
                    PlayerSettings.Android.keyaliasName
                );

                PlayerSettings.Android.keyaliasPass = EditorGUILayout.PasswordField(
                    "Key Alias Password",
                    PlayerSettings.Android.keyaliasPass
                );
            }
        }
    }

    private void DrawBuildOptionsSection()
    {
        EditorGUILayout.LabelField("Opções de Build & Saída", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            EditorUserBuildSettings.androidCreateSymbols = (AndroidCreateSymbols)EditorGUILayout.EnumPopup(
                "Create Symbols (.symbols.zip)",
                EditorUserBuildSettings.androidCreateSymbols
            );

            PlayerSettings.stripEngineCode = EditorGUILayout.Toggle(
                "Strip Engine Code",
                PlayerSettings.stripEngineCode
            );

            developmentTestApk = EditorGUILayout.Toggle(
                "Development Build (apenas APK teste)",
                developmentTestApk
            );

            using (new EditorGUILayout.HorizontalScope())
            {
                outputDir = EditorGUILayout.TextField("Pasta de Saída", outputDir);
                if (GUILayout.Button("...", GUILayout.Width(32)))
                {
                    string chosen = EditorUtility.OpenFolderPanel("Pasta de Saída", outputDir, "");
                    if (!string.IsNullOrEmpty(chosen))
                    {
                        outputDir = MakeRelativeToProjectIfInside(chosen);
                    }
                }
                if (GUILayout.Button("Abrir", GUILayout.Width(55)))
                {
                    string full = Path.GetFullPath(outputDir);
                    Directory.CreateDirectory(full);
                    EditorUtility.RevealInFinder(full);
                }
            }
        }
    }

    private void DrawScenesSection()
    {
        EditorGUILayout.LabelField("Cenas Incluídas no Build", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            var scenes = GetEnabledScenes();
            if (scenes.Length == 0)
            {
                EditorGUILayout.LabelField("Nenhuma cena habilitada.", EditorStyles.miniLabel);
            }
            else
            {
                for (int i = 0; i < scenes.Length; i++)
                {
                    EditorGUILayout.LabelField($"{i + 1}. {scenes[i]}", EditorStyles.miniLabel);
                }
            }

            if (GUILayout.Button("Abrir Build Settings (Gerenciar Cenas)"))
            {
                GetWindow(Type.GetType("UnityEditor.BuildPlayerWindow,UnityEditor"));
            }
        }
    }

    private void DrawBuildButtons()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            var prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.4f, 0.85f, 0.45f);
            if (GUILayout.Button("Gerar Build Google Play (.aab)", GUILayout.Height(38)))
            {
                RunBuild(isAppBundle: true, isDevelopment: false);
            }
            GUI.backgroundColor = prevBg;

            if (GUILayout.Button("Gerar APK de Teste (.apk)", GUILayout.Height(38), GUILayout.Width(190)))
            {
                RunBuild(isAppBundle: false, isDevelopment: developmentTestApk);
            }
        }

        EditorGUILayout.Space(4);
        if (GUILayout.Button("Capturar Screenshot para Google Play (Play Mode)", GUILayout.Height(28)))
        {
            string shotDir = Path.GetFullPath("Builds/Screenshots");
            Directory.CreateDirectory(shotDir);
            string shotPath = Path.Combine(shotDir, $"GirlPower_{DateTime.Now:yyyyMMdd_HHmmss}.png");
            ScreenCapture.CaptureScreenshot(shotPath);
            lastBuildLog = $"Screenshot agendada: {shotPath}";
            lastBuildMessageType = MessageType.Info;
        }
    }

    private void ApplyRecommendedSettings()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;

        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.stripEngineCode = true;

        if (!string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
        {
            PlayerSettings.Android.useCustomKeystore = true;
        }

        lastBuildLog = "Configurações recomendadas para Google Play aplicadas (IL2CPP, ARMv7+ARM64, AAB, Símbolos Públicos).";
        lastBuildMessageType = MessageType.Info;
    }

    private void RunBuild(bool isAppBundle, bool isDevelopment)
    {
        if (!ValidateBeforeBuild(isAppBundle, out string error))
        {
            lastBuildLog = error;
            lastBuildMessageType = MessageType.Error;
            EditorUtility.DisplayDialog("Erro na Validação", error, "OK");
            return;
        }

        if (isAppBundle && autoIncrementVersionCode)
        {
            PlayerSettings.Android.bundleVersionCode += 1;
        }

        EditorUserBuildSettings.buildAppBundle = isAppBundle;

        string ext = isAppBundle ? "aab" : "apk";
        string safeName = SanitizeFileName(PlayerSettings.productName);
        string fileName = $"{safeName}_v{PlayerSettings.bundleVersion}_c{PlayerSettings.Android.bundleVersionCode}.{ext}";
        string fullOutDir = Path.GetFullPath(outputDir);
        Directory.CreateDirectory(fullOutDir);
        string outputPath = Path.Combine(fullOutDir, fileName);

        var options = new BuildPlayerOptions
        {
            scenes = GetEnabledScenes(),
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = isDevelopment ? BuildOptions.Development : BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            double sizeMb = summary.totalSize / (1024.0 * 1024.0);
            lastBuildLog = $"Build concluído com sucesso!\nArquivo: {outputPath}\nTamanho: {sizeMb:F2} MB | Tempo: {summary.totalTime.TotalSeconds:F1}s";
            lastBuildMessageType = MessageType.Info;
            EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            lastBuildLog = $"Falha no build ({summary.result}). Erros: {summary.totalErrors}. Veja o Console para detalhes.";
            lastBuildMessageType = MessageType.Error;
        }
    }

    private static bool ValidateBeforeBuild(bool isAppBundle, out string error)
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            error = "A plataforma ativa não é Android. Clique em 'Trocar' no checklist antes de compilar.";
            return false;
        }

        if (GetEnabledScenes().Length == 0)
        {
            error = "Nenhuma cena está habilitada em Build Settings.";
            return false;
        }

        if (isAppBundle)
        {
            if (PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android) != ScriptingImplementation.IL2CPP)
            {
                error = "Google Play exige Scripting Backend IL2CPP para builds .aab com suporte a 64-bit.";
                return false;
            }

            if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            {
                error = "Google Play exige arquitetura ARM64 (64-bit) habilitada.";
                return false;
            }

            if (!ValidateKeystore(out string ksMsg))
            {
                error = $"Keystore inválida para release: {ksMsg}";
                return false;
            }
        }

        error = null;
        return true;
    }

    private static bool ValidateKeystore(out string message)
    {
        if (!PlayerSettings.Android.useCustomKeystore)
        {
            message = "Custom Keystore desativada (usará debug key)";
            return false;
        }

        string ksPath = PlayerSettings.Android.keystoreName;
        if (string.IsNullOrWhiteSpace(ksPath))
        {
            message = "Caminho da Keystore vazio";
            return false;
        }

        string resolved = Path.IsPathRooted(ksPath)
            ? ksPath
            : Path.GetFullPath(Path.Combine(Application.dataPath, "..", ksPath));

        if (!File.Exists(resolved))
        {
            message = $"Arquivo não encontrado: {ksPath}";
            return false;
        }

        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) ||
            string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName) ||
            string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
        {
            message = "Informe Keystore Password, Alias e Key Password";
            return false;
        }

        message = $"OK ({PlayerSettings.Android.keyaliasName})";
        return true;
    }

    private static string[] GetEnabledScenes()
    {
        return EditorBuildSettings.scenes
            .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
            .Select(s => s.path)
            .ToArray();
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return name.Replace(' ', '_');
    }

    private static string MakeRelativeToProjectIfInside(string fullPath)
    {
        string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        string normalizedFull = Path.GetFullPath(fullPath);
        if (normalizedFull.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
        {
            return normalizedFull.Substring(projectRoot.Length)
                .TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Replace('\\', '/');
        }
        return fullPath;
    }

    /// <summary>
    /// Ponto de entrada para builds automatizados via linha de comando (Unity -batchmode).
    /// Aceita variáveis de ambiente: KEYSTORE_PASS, KEYALIAS_PASS, BUILD_OUTPUT_DIR.
    /// </summary>
    public static void BuildGooglePlayFromCLI()
    {
        string ksPass = Environment.GetEnvironmentVariable("KEYSTORE_PASS");
        string aliasPass = Environment.GetEnvironmentVariable("KEYALIAS_PASS");
        if (!string.IsNullOrEmpty(ksPass)) PlayerSettings.Android.keystorePass = ksPass;
        if (!string.IsNullOrEmpty(aliasPass)) PlayerSettings.Android.keyaliasPass = aliasPass;

        string outDir = Environment.GetEnvironmentVariable("BUILD_OUTPUT_DIR");
        if (string.IsNullOrEmpty(outDir)) outDir = "Builds/Android";

        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;

        if (!ValidateBeforeBuild(true, out string validationError))
        {
            Debug.LogError($"[GooglePlayBuildTool] CLI validation failed: {validationError}");
            EditorApplication.Exit(1);
            return;
        }

        string safeName = SanitizeFileName(PlayerSettings.productName);
        string fileName = $"{safeName}_v{PlayerSettings.bundleVersion}_c{PlayerSettings.Android.bundleVersionCode}.aab";
        string fullOutDir = Path.GetFullPath(outDir);
        Directory.CreateDirectory(fullOutDir);

        var options = new BuildPlayerOptions
        {
            scenes = GetEnabledScenes(),
            locationPathName = Path.Combine(fullOutDir, fileName),
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"[GooglePlayBuildTool] CLI build failed: {report.summary.result} (Errors: {report.summary.totalErrors})");
            EditorApplication.Exit(1);
        }

        Debug.Log($"[GooglePlayBuildTool] CLI build succeeded: {options.locationPathName}");
        EditorApplication.Exit(0);
    }
}
