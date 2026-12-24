using GanimiKava.EditorTools;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine.Rendering;

namespace GanimiKava.Tests
{
    /// <summary>Guards the build settings. Run "Ganimi Kava > Setup > Run Project Setup" first.</summary>
    public class ProjectSettingsTests
    {
        [Test]
        public void AndroidBuildsBothArmArchitectures()
        {
            var architectures = PlayerSettings.Android.targetArchitectures;
            Assert.IsTrue((architectures & AndroidArchitecture.ARMv7) != 0, "ARMv7 is off");
            Assert.IsTrue((architectures & AndroidArchitecture.ARM64) != 0, "ARM64 is off");
        }

        [Test]
        public void AndroidUsesIl2Cpp()
        {
            Assert.AreEqual(ScriptingImplementation.IL2CPP, PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
        }

        [Test]
        public void PortraitIsDisabled()
        {
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
        }

        [Test]
        public void UniversalPipelineIsAssigned()
        {
            Assert.IsNotNull(GraphicsSettings.defaultRenderPipeline, "No render pipeline assigned");
        }

        [Test]
        public void BootSceneIsInBuild()
        {
            Assert.IsTrue(System.Array.Exists(EditorBuildSettings.scenes,
                s => s.enabled && s.path == ProjectSetup.BootScenePath));
        }
    }
}
