using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Darklight.Editor
{
    public static class DarklightMobileInspection
    {
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Install Android Build Support for this Unity editor first.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                throw new InvalidOperationException("Start the monitored editor with -buildTarget Android.");
            if (PlayerSettings.Android.useCustomKeystore)
                throw new InvalidOperationException("Inspection requires debug signing only.");
            DarklightDistributionAudioGuard.ValidateAssetTree();
            DarklightPreOficial065Builder.ValidateNormals();
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-darklightAndroidOutput");
            if(i<0 || i+1>=args.Length || !Path.IsPathRooted(args[i+1]))
                throw new ArgumentException("Supply a fresh absolute -darklightAndroidOutput folder.");
            string output=Path.GetFullPath(args[i+1]);
            if(Directory.Exists(output) || File.Exists(output))
                throw new IOException("Refusing to overwrite an existing inspection.");
            var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
            if(scenes.Length==0 || !scenes[0].EndsWith("/DarklightCampaign.unity",StringComparison.Ordinal))
                throw new InvalidOperationException("Missing campaign startup scene.");
            var target=NamedBuildTarget.Android;
            var id=PlayerSettings.GetApplicationIdentifier(target);
            var version=PlayerSettings.bundleVersion;
            var code=PlayerSettings.Android.bundleVersionCode;
            var architecture=PlayerSettings.Android.targetArchitectures;
            var backend=PlayerSettings.GetScriptingBackend(target);
            var orientation=PlayerSettings.defaultInterfaceOrientation;
            bool bundle=EditorUserBuildSettings.buildAppBundle;
            bool export=EditorUserBuildSettings.exportAsGoogleAndroidProject;
            bool split=PlayerSettings.Android.splitApplicationBinary;
            Directory.CreateDirectory(output);
            try
            {
                PlayerSettings.SetApplicationIdentifier(target,"com.darklight.requiem.inspection");
                PlayerSettings.bundleVersion="1.0";
                PlayerSettings.Android.bundleVersionCode=100;
                PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
                PlayerSettings.SetScriptingBackend(target,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                EditorUserBuildSettings.buildAppBundle=false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
                PlayerSettings.Android.splitApplicationBinary=false;
                string apk=Path.Combine(output,"Darklight-Mobile-1.0.apk");
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=scenes,target=BuildTarget.Android,locationPathName=apk,options=BuildOptions.CompressWithLz4HC
                });
                if(report.summary.result!=BuildResult.Succeeded || !File.Exists(apk))
                    throw new InvalidOperationException("APK failed: "+report.summary.result);
                Debug.Log("DARKLIGHT MOBILE 1.0 ARM64 "+new FileInfo(apk).Length+" bytes");
            }
            finally
            {
                EditorUserBuildSettings.buildAppBundle=bundle;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=export;
                PlayerSettings.Android.splitApplicationBinary=split;
                PlayerSettings.Android.targetArchitectures=architecture;
                PlayerSettings.SetScriptingBackend(target,backend);
                PlayerSettings.defaultInterfaceOrientation=orientation;
                PlayerSettings.Android.bundleVersionCode=code;
                PlayerSettings.bundleVersion=version;
                PlayerSettings.SetApplicationIdentifier(target,id);
            }
        }
    }
}
