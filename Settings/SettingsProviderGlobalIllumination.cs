using System;
using System.Collections.Generic;
using Basis.Scripts.Drivers;
using Basis.Scripts.Rendering;
using UnityEngine;
using UnityEngine.Scripting;

[assembly: AlwaysLinkAssembly]

#if !UNITY_ANDROID && !UNITY_WEBGL
namespace Basis.BasisUI
{
    public static class SettingsProviderGlobalIllumination
    {
        [RuntimeInitializeOnLoadMethod]
        private static void Register()
        {
            SettingsProvider.AddPackageSection(SettingsPackageSlot.GraphicsLighting, 0, BuildSection, ResetDefaults);
            SettingsProvider.AddPackageSection(SettingsPackageSlot.GraphicsLighting, 1, BuildReflectionsSection);
            SettingsProvider.AddPackageSection(SettingsPackageSlot.GraphicsDeveloper, 10, BuildDeveloperRows);
        }

        private static void ResetDefaults()
        {
            BasisSettingsDefaults.DevGiDebugView.ResetToDefault();
            BasisSettingsDefaults.UseGlobalIllumination.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSolution.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationMode.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationLayers.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationObscuranceRadius.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationFadeDistance.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationNormalBias.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationDistanceBias.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationBounceThreshold.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationFireflyClamp.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSkinnedMeshes.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationQuality.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationResolution.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationFallback.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationPathTracerBackend.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationPathTracerGpu.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationPathTracerInProcess.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationPathTracerRays.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationPathTracerAvatarRays.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationPathTracerRestir.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationIgnoreBakedEmission.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationLightmappedReceive.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationIntensity.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSaturation.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationObscurance.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationRayLength.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationCascadeOverride.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationCascadeCount.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationCascadeSpacing.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationCascadeSteps.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationCascadeMergeFix.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationWorldSpace.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationWorldLevels.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationWorldVoxelSize.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationTemporalResponse.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationTemporalFilter.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationWideBlur.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationAlternateEyes.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationWorldReflections.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationRayReuse.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationEmitters.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationEmitterIntensity.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationReflectionProbes.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSpecular.ResetToDefault();
            BasisSettingsDefaults.ReflectionsSolution.ResetToDefault();
            BasisSettingsDefaults.ReflectionsMode.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSpecularIntensity.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSpecularMaxRoughness.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSpecularRayLength.ResetToDefault();
            BasisSettingsDefaults.GlobalIlluminationSpecularFadeDistance.ResetToDefault();
        }

        private static readonly List<string> GiResolutionValues = new List<string> { "Full", "85", "75", "67", "Half", "Third", "Quarter" };

        private static List<string> GiResolutionLabels(bool pathTraced)
        {
            Vector2Int source = BasisGlobalIlluminationPass.LastSourceSize;
            if (source.x <= 0) { source = UnityEngine.XR.XRSettings.enabled && UnityEngine.XR.XRSettings.eyeTextureWidth > 0 ? new Vector2Int(UnityEngine.XR.XRSettings.eyeTextureWidth, UnityEngine.XR.XRSettings.eyeTextureHeight) : new Vector2Int(Screen.width, Screen.height); }
            List<string> labels = new List<string>(GiResolutionValues.Count);
            foreach (string value in GiResolutionValues)
            {
                Vector2Int size = BasisGlobalIlluminationSettings.TracedSize(SMModuleGlobalIlluminationURP.ReadResolution(value), pathTraced, source.x, source.y);
                labels.Add(size.x + " x " + size.y);
            }
            return labels;
        }

        /// <summary>The line under a row's name. A framework from before it had one shows the tooltip alone.</summary>
        private static void Describe(PanelComponent row, string key)
        {
            if (BasisLocalization.TryGet(key, out string line))
            {
                row.Descriptor.SetDescription(line);
            }
        }

        /// <summary>The card for the rows of a section that also holds a fold, so that the fold stands below the card and not in it.</summary>
        private static PanelElementDescriptor AddCard(PanelElementDescriptor box)
        {
            box.SetBackgroundVisible(false);
            PanelElementDescriptor card = PanelElementDescriptor.CreateNew(PanelElementDescriptor.ElementStyles.Group, box.ContentParent);
            if (card.Header != null)
            {
                card.Header.gameObject.SetActive(false);
            }
            return card;
        }

        private static void BuildSection(RectTransform container, RectTransform page)
        {
            PanelSectionToggle giToggle = PanelSectionToggle.CreateNewEntry(container);
            PanelElementDescriptor giBox = PanelSectionToggleHelpers.CreateCollapsibleContentGroup(
                giToggle,
                container,
                BasisLocalization.Get("settings.graphics.gi.title"),
                showGroupTitle: false);
            PanelElementDescriptor giGroup = AddCard(giBox);

            // The tracing internals live behind their own fold. They are the values that were fixed
            // constants until an artifact needed explaining, and moving one is how you find out which
            // of them is responsible - but none of them is a setting anybody should need to touch to
            // get a good picture, so they do not sit in front of the people who do not.
            PanelSectionToggle giAdvancedToggle = PanelSectionToggle.CreateNewEntry(giBox.ContentParent);
            PanelElementDescriptor giAdvanced = PanelSectionToggleHelpers.CreateCollapsibleContentGroup(
                giAdvancedToggle,
                giBox.ContentParent,
                BasisLocalization.TryGet("settings.smoothing.fine", out string fineTuning) ? fineTuning : BasisLocalization.Get("settings.graphics.gi.advanced"),
                showGroupTitle: false);

            PanelToggle toggleGi = PanelToggle.CreateNewEntry(giGroup.ContentParent);
            toggleGi.AssignBinding(BasisSettingsDefaults.UseGlobalIllumination);
            toggleGi.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.title"));
            toggleGi.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.enable.tooltip"));
            Describe(toggleGi, "settings.graphics.gi.enable.line");
            SettingsProviderBottleneckHints.Mark(toggleGi, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiSolution = PanelDropdown.CreateNewEntry(giGroup.ContentParent);
            dropdownGiSolution.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.solution"));
            dropdownGiSolution.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.solution.tooltip"));
            // SettingsProvider.AssignLightingSolutionEntries(dropdownGiSolution, BasisLightingSolutions.HasUnityGlobalIllumination, BasisSettingsDefaults.GlobalIlluminationSolution);
            if (BasisLightingSolutions.PicksUnityGlobalIllumination(BasisSettingsDefaults.GlobalIlluminationSolution.RawValue)) { BasisSettingsDefaults.GlobalIlluminationSolution.SetValue(BasisLightingSolutions.SolutionBasis); }
            SettingsProvider.AssignLightingSolutionEntries(dropdownGiSolution, false, BasisSettingsDefaults.GlobalIlluminationSolution);
            SettingsProviderBottleneckHints.Mark(dropdownGiSolution, BasisFrameCostSide.Gpu);
            Action<bool> showUnityGi = SettingsProviderUnityLighting.BuildGlobalIllumination(giGroup.ContentParent, RebuildGiLayout);

            bool giCanTrace = BasisGlobalIlluminationRayContext.HardwareSupported;

            PanelDropdown dropdownGiMode = PanelDropdown.CreateNewEntry(giGroup.ContentParent);
            dropdownGiMode.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.mode"));
            dropdownGiMode.Descriptor.SetTooltip(SettingsProvider.WithRayTracingNote(BasisLocalization.Get("settings.graphics.gi.mode.tooltip"), giCanTrace));
            Describe(dropdownGiMode, "settings.graphics.gi.mode.line");
            SMModuleGlobalIlluminationURP.AssignModeEntries(dropdownGiMode);
            dropdownGiMode.AssignBinding(BasisSettingsDefaults.GlobalIlluminationMode);
            SMModuleGlobalIlluminationURP.ShowRunningMode(dropdownGiMode);
            SettingsProviderBottleneckHints.Mark(dropdownGiMode, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiPathTracerBackend = null;
            if (BasisExternalRayTracer.BackendSelectable)
            {
                dropdownGiPathTracerBackend = PanelDropdown.CreateNewEntry(giAdvanced.ContentParent);
                dropdownGiPathTracerBackend.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.pathTracerBackend"));
                dropdownGiPathTracerBackend.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.pathTracerBackend.tooltip"));
                dropdownGiPathTracerBackend.AssignLocalizedEntries(
                    new List<string>(SMModuleGlobalIlluminationURP.PathTracerBackendOptions),
                    new List<string> { "settings.graphics.gi.pathTracerBackend.directx", "settings.graphics.gi.pathTracerBackend.vulkan" });
                dropdownGiPathTracerBackend.AssignBinding(BasisSettingsDefaults.GlobalIlluminationPathTracerBackend);
            }

            PanelDropdown dropdownGiPathTracerGpu = null;
            if (BasisExternalRayTracer.AdapterSelectable)
            {
                List<string> gpuEntries = new List<string> { BasisExternalRayTracer.AdapterDefault };
                List<string> gpuLabels = new List<string> { BasisLocalization.Get("settings.graphics.gi.pathTracerGpu.sameAsGame") };
                foreach (string gpu in BasisExternalRayTracer.Adapters) { gpuEntries.Add(gpu); gpuLabels.Add(gpu); }
                string savedGpu = BasisSettingsDefaults.GlobalIlluminationPathTracerGpu.RawValue;
                if (!string.IsNullOrEmpty(savedGpu) && !gpuEntries.Contains(savedGpu)) { gpuEntries.Add(savedGpu); gpuLabels.Add(savedGpu); }
                dropdownGiPathTracerGpu = PanelDropdown.CreateNewEntry(giAdvanced.ContentParent);
                dropdownGiPathTracerGpu.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.pathTracerGpu"));
                dropdownGiPathTracerGpu.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.pathTracerGpu.tooltip"));
                dropdownGiPathTracerGpu.AssignEntries(gpuEntries, gpuLabels);
                dropdownGiPathTracerGpu.AssignBinding(BasisSettingsDefaults.GlobalIlluminationPathTracerGpu);
            }

            PanelToggle toggleGiPathTracerInProcess = null;
            if (BasisExternalRayTracer.IsWindows)
            {
                toggleGiPathTracerInProcess = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
                toggleGiPathTracerInProcess.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.pathTracerInProcess"));
                toggleGiPathTracerInProcess.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.pathTracerInProcess.tooltip"));
                toggleGiPathTracerInProcess.AssignBinding(BasisSettingsDefaults.GlobalIlluminationPathTracerInProcess);
            }

            PanelDropdown dropdownGiPathTracerRays = PanelDropdown.CreateNewEntry(giGroup.ContentParent);
            dropdownGiPathTracerRays.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.pathTracerRays"));
            dropdownGiPathTracerRays.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.pathTracerRays.tooltip"));
            dropdownGiPathTracerRays.AssignLocalizedEntries(
                new List<string>(SMModuleGlobalIlluminationURP.PathTracerRayOptions),
                new List<string> { "settings.graphics.gi.pathTracerRays.auto", "settings.graphics.gi.pathTracerRays.2", "settings.graphics.gi.pathTracerRays.4", "settings.graphics.gi.pathTracerRays.8", "settings.graphics.gi.pathTracerRays.16", "settings.graphics.gi.pathTracerRays.32" });
            dropdownGiPathTracerRays.AssignBinding(BasisSettingsDefaults.GlobalIlluminationPathTracerRays);
            SettingsProviderBottleneckHints.Mark(dropdownGiPathTracerRays, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiPathTracerAvatarRays = PanelDropdown.CreateNewEntry(giGroup.ContentParent);
            dropdownGiPathTracerAvatarRays.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.pathTracerAvatarRays"));
            dropdownGiPathTracerAvatarRays.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.pathTracerAvatarRays.tooltip"));
            dropdownGiPathTracerAvatarRays.AssignLocalizedEntries(
                new List<string>(SMModuleGlobalIlluminationURP.PathTracerAvatarRayOptions),
                new List<string> { "settings.graphics.gi.pathTracerAvatarRays.off", "settings.graphics.gi.pathTracerRays.2", "settings.graphics.gi.pathTracerRays.4", "settings.graphics.gi.pathTracerRays.8", "settings.graphics.gi.pathTracerRays.16" });
            dropdownGiPathTracerAvatarRays.AssignBinding(BasisSettingsDefaults.GlobalIlluminationPathTracerAvatarRays);
            SettingsProviderBottleneckHints.Mark(dropdownGiPathTracerAvatarRays, BasisFrameCostSide.Gpu);

            PanelToggle toggleGiPathTracerRestir = PanelToggle.CreateNewEntry(giGroup.ContentParent);
            toggleGiPathTracerRestir.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.pathTracerRestir"));
            toggleGiPathTracerRestir.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.pathTracerRestir.tooltip"));
            toggleGiPathTracerRestir.AssignBinding(BasisSettingsDefaults.GlobalIlluminationPathTracerRestir);
            SettingsProviderBottleneckHints.Mark(toggleGiPathTracerRestir, BasisFrameCostSide.Gpu);

            PanelToggle toggleGiWorldSpace = PanelToggle.CreateNewEntry(giGroup.ContentParent);
            toggleGiWorldSpace.AssignBinding(BasisSettingsDefaults.GlobalIlluminationWorldSpace);
            toggleGiWorldSpace.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.worldSpace"));
            toggleGiWorldSpace.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.worldSpace.tooltip"));
            SettingsProviderBottleneckHints.Mark(toggleGiWorldSpace, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiLayers = PanelDropdown.CreateNewEntry(giAdvanced.ContentParent);
            dropdownGiLayers.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.layers"));
            dropdownGiLayers.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.layers.tooltip"));
            dropdownGiLayers.AssignLocalizedEntries(
                new List<string>(SMModuleGlobalIlluminationURP.LayersOptions),
                new List<string>(SMModuleGlobalIlluminationURP.LayersLocalizationKeys));
            dropdownGiLayers.AssignBinding(BasisSettingsDefaults.GlobalIlluminationLayers);
            SettingsProviderBottleneckHints.Mark(dropdownGiLayers, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiSkinned = PanelDropdown.CreateNewEntry(giAdvanced.ContentParent);
            dropdownGiSkinned.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.skinned"));
            dropdownGiSkinned.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.skinned.tooltip"));
            dropdownGiSkinned.AssignLocalizedEntries(
                new List<string> { "Off", "Proxy" },
                new List<string> { "settings.graphics.gi.skinned.off", "settings.graphics.gi.skinned.proxy" });
            dropdownGiSkinned.AssignBinding(BasisSettingsDefaults.GlobalIlluminationSkinnedMeshes);
            SettingsProviderBottleneckHints.Mark(dropdownGiSkinned, BasisFrameCostSide.Cpu);

            PanelDropdown dropdownGiQuality = PanelDropdown.CreateNewEntry(giGroup.ContentParent);
            dropdownGiQuality.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.quality"));
            dropdownGiQuality.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.quality.tooltip"));
            Describe(dropdownGiQuality, "settings.graphics.gi.quality.line");
            dropdownGiQuality.AssignLocalizedEntries(
                new List<string> { "Low", "Medium", "High", "Ultra" },
                new List<string> { "settings.graphics.quality.low", "settings.graphics.quality.medium", "settings.graphics.quality.high", "settings.graphics.quality.ultra" });
            dropdownGiQuality.AssignBinding(BasisSettingsDefaults.GlobalIlluminationQuality);
            SettingsProviderBottleneckHints.Mark(dropdownGiQuality, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiResolution = PanelDropdown.CreateNewEntry(giGroup.ContentParent);
            dropdownGiResolution.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.resolution"));
            dropdownGiResolution.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.resolution.tooltip"));
            Describe(dropdownGiResolution, "settings.graphics.gi.resolution.line");
            dropdownGiResolution.AssignEntries(GiResolutionValues, GiResolutionLabels(false));
            dropdownGiResolution.AssignBinding(BasisSettingsDefaults.GlobalIlluminationResolution);
            SettingsProviderBottleneckHints.Mark(dropdownGiResolution, BasisFrameCostSide.Gpu);

            PanelSlider sliderGiIntensity = PanelSlider.CreateEntryAndBind(
                giGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.intensity"),
                    "",
                    BasisSettingsDefaults.GI_INTENSITY_MIN,
                    BasisSettingsDefaults.GI_INTENSITY_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationIntensity);
            sliderGiIntensity.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.intensity.tooltip"));
            Describe(sliderGiIntensity, "settings.graphics.gi.intensity.line");


            PanelSlider sliderGiSaturation = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.saturation"),
                    "",
                    BasisSettingsDefaults.GI_SATURATION_MIN,
                    BasisSettingsDefaults.GI_SATURATION_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationSaturation);
            sliderGiSaturation.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.saturation.tooltip"));

            PanelSlider sliderGiObscurance = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.obscurance"),
                    "",
                    BasisSettingsDefaults.GI_OBSCURANCE_MIN,
                    BasisSettingsDefaults.GI_OBSCURANCE_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationObscurance);
            sliderGiObscurance.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.obscurance.tooltip"));

            PanelSlider sliderGiRayLength = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.rayLength"),
                    "",
                    BasisSettingsDefaults.GI_RAY_LENGTH_MIN,
                    BasisSettingsDefaults.GI_RAY_LENGTH_MAX,
                    false, 1, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationRayLength);
            sliderGiRayLength.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.rayLength.tooltip"));
            SettingsProviderBottleneckHints.Mark(sliderGiRayLength, BasisFrameCostSide.Gpu);

            PanelToggle toggleGiCascadeOverride = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiCascadeOverride.AssignBinding(BasisSettingsDefaults.GlobalIlluminationCascadeOverride);
            toggleGiCascadeOverride.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.cascadeOverride"));
            toggleGiCascadeOverride.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.cascadeOverride.tooltip"));
            SettingsProviderBottleneckHints.Mark(toggleGiCascadeOverride, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownGiCascadeSpacing = PanelDropdown.CreateNewEntry(giAdvanced.ContentParent);
            dropdownGiCascadeSpacing.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.cascadeSpacing"));
            dropdownGiCascadeSpacing.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.cascadeSpacing.tooltip"));
            dropdownGiCascadeSpacing.AssignEntries(new List<string>(SMModuleGlobalIlluminationURP.CascadeSpacingOptions));
            dropdownGiCascadeSpacing.AssignBinding(BasisSettingsDefaults.GlobalIlluminationCascadeSpacing);
            SettingsProviderBottleneckHints.Mark(dropdownGiCascadeSpacing, BasisFrameCostSide.Gpu);

            PanelSlider sliderGiCascadeCount = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.cascadeCount"),
                    "",
                    BasisSettingsDefaults.GI_CASCADE_COUNT_MIN,
                    BasisSettingsDefaults.GI_CASCADE_COUNT_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationCascadeCount);
            sliderGiCascadeCount.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.cascadeCount.tooltip"));

            PanelSlider sliderGiCascadeSteps = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.cascadeSteps"),
                    "",
                    BasisSettingsDefaults.GI_CASCADE_STEPS_MIN,
                    BasisSettingsDefaults.GI_CASCADE_STEPS_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationCascadeSteps);
            sliderGiCascadeSteps.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.cascadeSteps.tooltip"));
            SettingsProviderBottleneckHints.Mark(sliderGiCascadeSteps, BasisFrameCostSide.Gpu);

            PanelSlider sliderGiWorldLevels = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.worldLevels"),
                    "",
                    BasisSettingsDefaults.GI_WORLD_LEVELS_MIN,
                    BasisSettingsDefaults.GI_WORLD_LEVELS_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationWorldLevels);
            sliderGiWorldLevels.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.worldLevels.tooltip"));
            SettingsProviderBottleneckHints.Mark(sliderGiWorldLevels, BasisFrameCostSide.Gpu);

            PanelSlider sliderGiWorldVoxelSize = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.worldVoxelSize"),
                    "",
                    BasisSettingsDefaults.GI_WORLD_VOXEL_SIZE_MIN,
                    BasisSettingsDefaults.GI_WORLD_VOXEL_SIZE_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationWorldVoxelSize);
            sliderGiWorldVoxelSize.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.worldVoxelSize.tooltip"));

            PanelToggle toggleGiCascadeMergeFix = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiCascadeMergeFix.AssignBinding(BasisSettingsDefaults.GlobalIlluminationCascadeMergeFix);
            toggleGiCascadeMergeFix.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.cascadeMergeFix"));
            toggleGiCascadeMergeFix.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.cascadeMergeFix.tooltip"));
            SettingsProviderBottleneckHints.Mark(toggleGiCascadeMergeFix, BasisFrameCostSide.Gpu);

            PanelToggle toggleGiWideBlur = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiWideBlur.AssignBinding(BasisSettingsDefaults.GlobalIlluminationWideBlur);
            toggleGiWideBlur.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.wideBlur"));
            toggleGiWideBlur.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.wideBlur.tooltip"));

            PanelToggle toggleGiAlternateEyes = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiAlternateEyes.AssignBinding(BasisSettingsDefaults.GlobalIlluminationAlternateEyes);
            toggleGiAlternateEyes.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.alternateEyes"));
            toggleGiAlternateEyes.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.alternateEyes.tooltip"));

            PanelToggle toggleGiTemporal = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiTemporal.AssignBinding(BasisSettingsDefaults.GlobalIlluminationTemporalFilter);
            toggleGiTemporal.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.temporalFilter"));
            toggleGiTemporal.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.temporalFilter.tooltip"));

            PanelSlider sliderGiTemporalResponse = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.temporalResponse"),
                    "",
                    BasisSettingsDefaults.GI_TEMPORAL_RESPONSE_MIN,
                    BasisSettingsDefaults.GI_TEMPORAL_RESPONSE_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationTemporalResponse);
            sliderGiTemporalResponse.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.temporalResponse.tooltip"));

            PanelDropdown dropdownGiFallback = PanelDropdown.CreateNewEntry(giAdvanced.ContentParent);
            dropdownGiFallback.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.fallback"));
            dropdownGiFallback.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.fallback.tooltip"));
            dropdownGiFallback.AssignLocalizedEntries(
                new List<string> { "None", "Sky", "Reflection Probe" },
                new List<string> { "settings.graphics.gi.fallback.none", "settings.graphics.gi.fallback.sky", "settings.graphics.gi.fallback.probe" });
            dropdownGiFallback.AssignBinding(BasisSettingsDefaults.GlobalIlluminationFallback);

            // Ray traced only - screen space has no per-surface baked-emissive flag to check, it just
            // reads whatever is already on screen.
            PanelToggle toggleGiIgnoreBakedEmission = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiIgnoreBakedEmission.AssignBinding(BasisSettingsDefaults.GlobalIlluminationIgnoreBakedEmission);
            toggleGiIgnoreBakedEmission.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.ignoreBakedEmission"));
            toggleGiIgnoreBakedEmission.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.ignoreBakedEmission.tooltip"));

            // Both modes: a lightmapped surface's own bounce and occlusion are already in its lightmap,
            // and this is how much of the realtime effect it still receives on top.
            PanelSlider sliderGiLightmappedReceive = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.lightmappedReceive"),
                    "",
                    BasisSettingsDefaults.GI_LIGHTMAPPED_RECEIVE_MIN,
                    BasisSettingsDefaults.GI_LIGHTMAPPED_RECEIVE_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationLightmappedReceive);
            sliderGiLightmappedReceive.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.lightmappedReceive.tooltip"));

            PanelToggle toggleGiRayReuse = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiRayReuse.AssignBinding(BasisSettingsDefaults.GlobalIlluminationRayReuse);
            toggleGiRayReuse.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.rayReuse"));
            toggleGiRayReuse.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.rayReuse.tooltip"));

            PanelToggle toggleGiEmitters = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiEmitters.AssignBinding(BasisSettingsDefaults.GlobalIlluminationEmitters);
            toggleGiEmitters.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.emitters"));
            toggleGiEmitters.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.emitters.tooltip"));

            PanelSlider sliderGiEmitterIntensity = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.emitterIntensity"),
                    "",
                    BasisSettingsDefaults.GI_EMITTER_INTENSITY_MIN,
                    BasisSettingsDefaults.GI_EMITTER_INTENSITY_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationEmitterIntensity);
            sliderGiEmitterIntensity.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.emitterIntensity.tooltip"));

            PanelToggle toggleGiReflectionProbes = PanelToggle.CreateNewEntry(giAdvanced.ContentParent);
            toggleGiReflectionProbes.AssignBinding(BasisSettingsDefaults.GlobalIlluminationReflectionProbes);
            toggleGiReflectionProbes.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.gi.reflectionProbes"));
            toggleGiReflectionProbes.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.reflectionProbes.tooltip"));
            SettingsProviderBottleneckHints.Mark(toggleGiReflectionProbes, BasisFrameCostSide.Gpu);

            PanelSlider sliderGiObscuranceRadius = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.obscuranceRadius"),
                    "",
                    BasisSettingsDefaults.GI_OBSCURANCE_RADIUS_MIN,
                    BasisSettingsDefaults.GI_OBSCURANCE_RADIUS_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationObscuranceRadius);
            sliderGiObscuranceRadius.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.obscuranceRadius.tooltip"));

            PanelSlider sliderGiFadeDistance = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.fadeDistance"),
                    "",
                    BasisSettingsDefaults.GI_FADE_DISTANCE_MIN,
                    BasisSettingsDefaults.GI_FADE_DISTANCE_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationFadeDistance);
            sliderGiFadeDistance.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.fadeDistance.tooltip"));

            PanelSlider sliderGiNormalBias = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.normalBias"),
                    "",
                    BasisSettingsDefaults.GI_NORMAL_BIAS_MIN,
                    BasisSettingsDefaults.GI_NORMAL_BIAS_MAX,
                    false, 3, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationNormalBias);
            sliderGiNormalBias.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.normalBias.tooltip"));

            PanelSlider sliderGiDistanceBias = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.distanceBias"),
                    "",
                    BasisSettingsDefaults.GI_DISTANCE_BIAS_MIN,
                    BasisSettingsDefaults.GI_DISTANCE_BIAS_MAX,
                    false, 4, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationDistanceBias);
            sliderGiDistanceBias.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.distanceBias.tooltip"));

            PanelSlider sliderGiBounceThreshold = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.bounceThreshold"),
                    "",
                    BasisSettingsDefaults.GI_BOUNCE_THRESHOLD_MIN,
                    BasisSettingsDefaults.GI_BOUNCE_THRESHOLD_MAX,
                    false, 3, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationBounceThreshold);
            sliderGiBounceThreshold.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.bounceThreshold.tooltip"));

            PanelSlider sliderGiFireflyClamp = PanelSlider.CreateEntryAndBind(
                giAdvanced.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.fireflyClamp"),
                    "",
                    BasisSettingsDefaults.GI_FIREFLY_CLAMP_MIN,
                    BasisSettingsDefaults.GI_FIREFLY_CLAMP_MAX,
                    false, 1, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationFireflyClamp);
            sliderGiFireflyClamp.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.fireflyClamp.tooltip"));

            PanelSectionToggleHelpers.FinalizeCollapsibleGroup(giAdvancedToggle, giAdvanced, false,
                _ => RebuildGiLayout());

            void SetGiRowsActive(bool val)
            {
                bool basisSolution = !BasisLightingSolutions.PicksUnityGlobalIllumination(dropdownGiSolution.Value);
                bool basis = val && basisSolution;
                bool rayTraced = basis && giCanTrace && dropdownGiMode.Value == "Ray Traced";
                // dropdownGiSolution.Descriptor.SetActive(val);
                dropdownGiSolution.Descriptor.SetActive(false);
                showUnityGi(val && !basis);
                dropdownGiMode.Descriptor.SetActive(basisSolution);
                bool pathTracedPicked = basisSolution && dropdownGiMode.Value == "Path Traced (Baked)";
                bool pathTraced = basis && pathTracedPicked;
                if (dropdownGiPathTracerBackend != null) { dropdownGiPathTracerBackend.Descriptor.SetActive(pathTracedPicked); }
                if (dropdownGiPathTracerGpu != null) { dropdownGiPathTracerGpu.Descriptor.SetActive(pathTracedPicked); }
                if (toggleGiPathTracerInProcess != null)
                {
                    toggleGiPathTracerInProcess.Descriptor.SetActive(pathTracedPicked);
                }
                dropdownGiPathTracerRays.Descriptor.SetActive(pathTraced);
                dropdownGiPathTracerAvatarRays.Descriptor.SetActive(pathTraced);
                toggleGiPathTracerRestir.Descriptor.SetActive(pathTraced);
                bool cascades = basis && !rayTraced;
                toggleGiWorldSpace.Descriptor.SetActive(cascades);
                sliderGiWorldLevels.Descriptor.SetActive(cascades && toggleGiWorldSpace.Value);
                sliderGiWorldVoxelSize.Descriptor.SetActive(cascades && toggleGiWorldSpace.Value);
                toggleGiCascadeOverride.Descriptor.SetActive(cascades);
                dropdownGiCascadeSpacing.Descriptor.SetActive(cascades && toggleGiCascadeOverride.Value);
                sliderGiCascadeCount.Descriptor.SetActive(cascades && toggleGiCascadeOverride.Value);
                sliderGiCascadeSteps.Descriptor.SetActive(cascades && toggleGiCascadeOverride.Value);
                toggleGiCascadeMergeFix.Descriptor.SetActive(cascades && toggleGiCascadeOverride.Value);
                // Both of these describe what goes into the acceleration structure, which only the ray
                // traced path builds. On screen space the trace walks the depth buffer, so neither has
                // anything to act on and showing them promises a control that does nothing.
                dropdownGiLayers.Descriptor.SetActive(rayTraced);
                dropdownGiSkinned.Descriptor.SetActive(rayTraced);
                dropdownGiQuality.Descriptor.SetActive(basis);
                dropdownGiResolution.Descriptor.SetActive(basis);
                if (basis) { dropdownGiResolution.AssignEntries(GiResolutionValues, GiResolutionLabels(pathTraced)); }
                sliderGiIntensity.Descriptor.SetActive(basis);
                sliderGiSaturation.Descriptor.SetActive(basis);
                sliderGiObscurance.Descriptor.SetActive(basis);
                sliderGiRayLength.Descriptor.SetActive(basis);
                toggleGiWideBlur.Descriptor.SetActive(basis);
                toggleGiAlternateEyes.Descriptor.SetActive(cascades);
                toggleGiTemporal.Descriptor.SetActive(basis);
                sliderGiTemporalResponse.Descriptor.SetActive(basis && toggleGiTemporal.Value);
                dropdownGiFallback.Descriptor.SetActive(basis);
                toggleGiIgnoreBakedEmission.Descriptor.SetActive(rayTraced);
                sliderGiLightmappedReceive.Descriptor.SetActive(basis);
                toggleGiRayReuse.Descriptor.SetActive(basis && !rayTraced);
                toggleGiEmitters.Descriptor.SetActive(basis);
                sliderGiEmitterIntensity.Descriptor.SetActive(basis && toggleGiEmitters.Value);
                toggleGiReflectionProbes.Descriptor.SetActive(basis);

                // The fold itself goes with the effect, so turning global illumination off does not
                // leave a section header standing over nothing.
                PanelSectionToggleHelpers.SetSectionVisible(giAdvancedToggle, giAdvanced, basis);

                // Obscurance radius, fade distance and the firefly ceiling are read by both traces.
                sliderGiObscuranceRadius.Descriptor.SetActive(basis);
                sliderGiFadeDistance.Descriptor.SetActive(basis);
                sliderGiFireflyClamp.Descriptor.SetActive(basis);

                // The ray origin offsets and the bounce cutoff only exist on the traced path - the
                // screen space march walks the depth buffer and has no ray origin to push off a surface.
                sliderGiNormalBias.Descriptor.SetActive(rayTraced);
                sliderGiDistanceBias.Descriptor.SetActive(rayTraced);
                sliderGiBounceThreshold.Descriptor.SetActive(rayTraced);
            }

            // The card first, then from the innermost open box up to the page.
            void RebuildGiLayout()
            {
                PanelElementDescriptor.RebuildLayoutChain(giGroup.ContentParent, giGroup.rectTransform);
                PanelElementDescriptor.RebuildLayoutChain(giAdvanced.gameObject.activeInHierarchy ? giAdvanced.ContentParent : giBox.ContentParent, page);
            }

            SetGiRowsActive(toggleGi.Value);
            dropdownGiMode.OnValueChanged += (_) =>
            {
                SetGiRowsActive(toggleGi.Value);
                RebuildGiLayout();
            };
            toggleGiWorldSpace.OnValueChanged += (_) =>
            {
                SetGiRowsActive(toggleGi.Value);
                RebuildGiLayout();
            };
            toggleGiCascadeOverride.OnValueChanged += (_) =>
            {
                SetGiRowsActive(toggleGi.Value);
                RebuildGiLayout();
            };
            toggleGiTemporal.OnValueChanged += (_) =>
            {
                SetGiRowsActive(toggleGi.Value);
                RebuildGiLayout();
            };
            toggleGiEmitters.OnValueChanged += (_) =>
            {
                SetGiRowsActive(toggleGi.Value);
                RebuildGiLayout();
            };
            dropdownGiSolution.OnValueChanged += (_) =>
            {
                SetGiRowsActive(toggleGi.Value);
                RebuildGiLayout();
            };
            toggleGi.OnValueChanged += (val) =>
            {
                SetGiRowsActive(val);
                RebuildGiLayout();
            };

            if (Application.platform == RuntimePlatform.Android)
            {
                toggleGi.SetInteractable(false, BasisLocalization.Get("settings.graphics.gi.unsupported"));
            }

            PanelSectionToggleHelpers.FinalizeCollapsibleGroup(giToggle, giBox, false,
                _ => RebuildGiLayout());
        }

        private static void BuildReflectionsSection(RectTransform container, RectTransform page)
        {
            PanelSectionToggle reflectionsToggle = PanelSectionToggle.CreateNewEntry(container);
            PanelElementDescriptor reflectionsGroup = PanelSectionToggleHelpers.CreateCollapsibleContentGroup(
                reflectionsToggle,
                container,
                BasisLocalization.Get("settings.graphics.reflections.title"),
                showGroupTitle: false);

            PanelToggle toggleWorldReflections = PanelToggle.CreateNewEntry(reflectionsGroup.ContentParent);
            toggleWorldReflections.AssignBinding(BasisSettingsDefaults.GlobalIlluminationWorldReflections);
            toggleWorldReflections.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.reflections.world"));
            toggleWorldReflections.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.reflections.world.tooltip"));
            Describe(toggleWorldReflections, "settings.graphics.reflections.world.line");
            SettingsProviderBottleneckHints.Mark(toggleWorldReflections, BasisFrameCostSide.Gpu);

            PanelToggle toggleReflections = PanelToggle.CreateNewEntry(reflectionsGroup.ContentParent);
            toggleReflections.AssignBinding(BasisSettingsDefaults.GlobalIlluminationSpecular);
            toggleReflections.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.reflections.title"));
            toggleReflections.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.reflections.enable.tooltip"));
            Describe(toggleReflections, "settings.graphics.reflections.enable.line");
            SettingsProviderBottleneckHints.Mark(toggleReflections, BasisFrameCostSide.Gpu);

            PanelDropdown dropdownReflectionsSolution = PanelDropdown.CreateNewEntry(reflectionsGroup.ContentParent);
            dropdownReflectionsSolution.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.reflections.solution"));
            dropdownReflectionsSolution.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.reflections.solution.tooltip"));
            SettingsProvider.AssignLightingSolutionEntries(dropdownReflectionsSolution, BasisLightingSolutions.HasUnityReflections, BasisSettingsDefaults.ReflectionsSolution);
            SettingsProviderBottleneckHints.Mark(dropdownReflectionsSolution, BasisFrameCostSide.Gpu);
            Action<bool> showUnityReflections = SettingsProviderUnityLighting.BuildReflections(reflectionsGroup.ContentParent, RebuildReflectionsLayout);

            bool reflectionsCanTrace = BasisGlobalIlluminationRayContext.HardwareSupported;

            PanelDropdown dropdownReflectionsMode = PanelDropdown.CreateNewEntry(reflectionsGroup.ContentParent);
            dropdownReflectionsMode.Descriptor.SetTitle(BasisLocalization.Get("settings.graphics.reflections.mode"));
            dropdownReflectionsMode.Descriptor.SetTooltip(SettingsProvider.WithRayTracingNote(BasisLocalization.Get("settings.graphics.reflections.mode.tooltip"), reflectionsCanTrace));
            Describe(dropdownReflectionsMode, "settings.graphics.reflections.mode.line");
            dropdownReflectionsMode.AssignLocalizedEntries(
                new List<string> { "Screen Space", "Ray Traced" },
                new List<string> { "settings.graphics.gi.mode.screenSpace", "settings.graphics.gi.mode.rayTraced" });
            dropdownReflectionsMode.AssignBinding(BasisSettingsDefaults.ReflectionsMode);
            SettingsProviderBottleneckHints.Mark(dropdownReflectionsMode, BasisFrameCostSide.Gpu);

            PanelSlider sliderReflectionsIntensity = PanelSlider.CreateEntryAndBind(
                reflectionsGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.specularIntensity"),
                    "",
                    BasisSettingsDefaults.GI_SPECULAR_INTENSITY_MIN,
                    BasisSettingsDefaults.GI_SPECULAR_INTENSITY_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationSpecularIntensity);
            sliderReflectionsIntensity.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.specularIntensity.tooltip"));

            PanelSlider sliderReflectionsMaxRoughness = PanelSlider.CreateEntryAndBind(
                reflectionsGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.specularMaxRoughness"),
                    "",
                    BasisSettingsDefaults.GI_SPECULAR_MAX_ROUGHNESS_MIN,
                    BasisSettingsDefaults.GI_SPECULAR_MAX_ROUGHNESS_MAX,
                    false, 2, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationSpecularMaxRoughness);
            sliderReflectionsMaxRoughness.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.specularMaxRoughness.tooltip"));

            PanelSlider sliderReflectionsRayLength = PanelSlider.CreateEntryAndBind(
                reflectionsGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.specularRayLength"),
                    "",
                    BasisSettingsDefaults.GI_SPECULAR_RAY_LENGTH_MIN,
                    BasisSettingsDefaults.GI_SPECULAR_RAY_LENGTH_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationSpecularRayLength);
            sliderReflectionsRayLength.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.specularRayLength.tooltip"));
            SettingsProviderBottleneckHints.Mark(sliderReflectionsRayLength, BasisFrameCostSide.Gpu);

            PanelSlider sliderReflectionsFadeDistance = PanelSlider.CreateEntryAndBind(
                reflectionsGroup.ContentParent,
                new PanelSlider.SliderSettings(BasisLocalization.Get("settings.graphics.gi.specularFadeDistance"),
                    "",
                    BasisSettingsDefaults.GI_SPECULAR_FADE_DISTANCE_MIN,
                    BasisSettingsDefaults.GI_SPECULAR_FADE_DISTANCE_MAX,
                    false, 0, ValueDisplayMode.Raw),
                BasisSettingsDefaults.GlobalIlluminationSpecularFadeDistance);
            sliderReflectionsFadeDistance.Descriptor.SetTooltip(BasisLocalization.Get("settings.graphics.gi.specularFadeDistance.tooltip"));

            void SetReflectionRowsActive(bool val)
            {
                bool basis = val && !BasisLightingSolutions.PicksUnityReflections(dropdownReflectionsSolution.Value);
                dropdownReflectionsSolution.Descriptor.SetActive(val && BasisLightingSolutions.HasUnityReflections);
                showUnityReflections(val && !basis);
                dropdownReflectionsMode.Descriptor.SetActive(basis);
                sliderReflectionsIntensity.Descriptor.SetActive(basis);
                sliderReflectionsMaxRoughness.Descriptor.SetActive(basis);
                sliderReflectionsRayLength.Descriptor.SetActive(basis);
                sliderReflectionsFadeDistance.Descriptor.SetActive(basis);
            }

            void RebuildReflectionsLayout() =>
                PanelElementDescriptor.RebuildLayoutChain(reflectionsGroup.ContentParent, page);

            SetReflectionRowsActive(toggleReflections.Value);
            dropdownReflectionsSolution.OnValueChanged += (_) =>
            {
                SetReflectionRowsActive(toggleReflections.Value);
                RebuildReflectionsLayout();
            };
            toggleReflections.OnValueChanged += (val) =>
            {
                SetReflectionRowsActive(val);
                RebuildReflectionsLayout();
            };

            PanelSectionToggleHelpers.FinalizeCollapsibleGroup(reflectionsToggle, reflectionsGroup, false,
                _ => RebuildReflectionsLayout());
        }

        private static void BuildDeveloperRows(RectTransform container, RectTransform page)
        {
            PanelDropdown dropdownGiDebug = PanelDropdown.CreateNewEntry(container);
            dropdownGiDebug.Descriptor.SetTitle(BasisLocalization.Get("settings.developer.giDebug"));
            dropdownGiDebug.Descriptor.SetTooltip(BasisLocalization.Get("settings.developer.giDebug.tooltip"));
            dropdownGiDebug.AssignLocalizedEntries(
                new List<string> { "Off", "Indirect", "Obscurance", "Normals", "Ray Hits", "Indirect Only" },
                new List<string> { "ui.option.off", "settings.developer.giDebug.indirect", "settings.developer.giDebug.obscurance", "settings.developer.giDebug.normals", "settings.developer.giDebug.rayHits", "settings.developer.giDebug.indirectOnly" });
            dropdownGiDebug.AssignBinding(BasisSettingsDefaults.DevGiDebugView);
        }
    }
}
#endif
