using System.Runtime.InteropServices;
using System.Text;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G4a (A 1.49.0, Weisungen P12-580/588/589): die wenigen Vulkan-Aufrufe der Vulkan-Probe
/// (<see cref="VulkanProbe"/>), ohne Fremdbibliothek (nur Messung; welche Bibliothek G4b nimmt, entscheidet Nico nach der
/// Meldung). Die Bibliothek des Systems wird nur geladen, wenn die Probe laeuft; fehlt sie, meldet die Probe "kein Vulkan".
/// Alle Funktionen kommen ueber vkGetInstanceProcAddr/vkGetDeviceProcAddr (gleich auf Windows, Linux, Android, Mac).
/// Aufbau der Strukturen wie in vulkan_core.h (64 Bit; Handles ohne Zuteilung als ulong).
/// </summary>
internal static unsafe partial class VulkanRoh
{
    public const int Erfolg = 0;

    // VkStructureType
    public const uint StApplicationInfo = 0, StInstanceCreateInfo = 1, StDeviceQueueCreateInfo = 2, StDeviceCreateInfo = 3,
        StSubmitInfo = 4, StMemoryAllocateInfo = 5, StFenceCreateInfo = 8, StBufferCreateInfo = 12, StImageCreateInfo = 14,
        StImageViewCreateInfo = 15, StShaderModuleCreateInfo = 16, StPipelineShaderStageCreateInfo = 18,
        StPipelineVertexInputStateCreateInfo = 19, StPipelineInputAssemblyStateCreateInfo = 20, StPipelineViewportStateCreateInfo = 22,
        StPipelineRasterizationStateCreateInfo = 23, StPipelineMultisampleStateCreateInfo = 24, StPipelineColorBlendStateCreateInfo = 26,
        StGraphicsPipelineCreateInfo = 28, StPipelineLayoutCreateInfo = 30, StFramebufferCreateInfo = 37, StRenderPassCreateInfo = 38,
        StCommandPoolCreateInfo = 39, StCommandBufferAllocateInfo = 40, StCommandBufferBeginInfo = 42, StRenderPassBeginInfo = 43;

    [StructLayout(LayoutKind.Sequential)]
    public struct ApplicationInfo
    {
        public uint SType; public nint PNext; public nint PApplicationName; public uint ApplicationVersion; public nint PEngineName;
        public uint EngineVersion; public uint ApiVersion;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct InstanceCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public ApplicationInfo* PApplicationInfo; public uint EnabledLayerCount;
        public nint PpEnabledLayerNames; public uint EnabledExtensionCount; public nint PpEnabledExtensionNames;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct QueueFamilyProperties
    {
        public uint QueueFlags; public uint QueueCount; public uint TimestampValidBits; public uint W; public uint H; public uint D;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DeviceQueueCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint QueueFamilyIndex; public uint QueueCount; public float* PQueuePriorities;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DeviceCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint QueueCreateInfoCount; public DeviceQueueCreateInfo* PQueueCreateInfos;
        public uint EnabledLayerCount; public nint PpEnabledLayerNames; public uint EnabledExtensionCount; public nint PpEnabledExtensionNames;
        public nint PEnabledFeatures;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImageCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint ImageType; public uint Format; public uint W; public uint H; public uint D;
        public uint MipLevels; public uint ArrayLayers; public uint Samples; public uint Tiling; public uint Usage; public uint SharingMode;
        public uint QueueFamilyIndexCount; public nint PQueueFamilyIndices; public uint InitialLayout;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryRequirements
    {
        public ulong Size; public ulong Alignment; public uint MemoryTypeBits;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryAllocateInfo
    {
        public uint SType; public nint PNext; public ulong AllocationSize; public uint MemoryTypeIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImageViewCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public ulong Image; public uint ViewType; public uint Format;
        public uint R; public uint G; public uint B; public uint A;
        public uint AspectMask; public uint BaseMipLevel; public uint LevelCount; public uint BaseArrayLayer; public uint LayerCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AttachmentDescription
    {
        public uint Flags; public uint Format; public uint Samples; public uint LoadOp; public uint StoreOp; public uint StencilLoadOp;
        public uint StencilStoreOp; public uint InitialLayout; public uint FinalLayout;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AttachmentReference
    {
        public uint Attachment; public uint Layout;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SubpassDescription
    {
        public uint Flags; public uint PipelineBindPoint; public uint InputAttachmentCount; public nint PInputAttachments;
        public uint ColorAttachmentCount; public AttachmentReference* PColorAttachments; public nint PResolveAttachments;
        public nint PDepthStencilAttachment; public uint PreserveAttachmentCount; public nint PPreserveAttachments;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RenderPassCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint AttachmentCount; public AttachmentDescription* PAttachments;
        public uint SubpassCount; public SubpassDescription* PSubpasses; public uint DependencyCount; public nint PDependencies;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FramebufferCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public ulong RenderPass; public uint AttachmentCount; public ulong* PAttachments;
        public uint Width; public uint Height; public uint Layers;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ShaderModuleCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public nuint CodeSize; public uint* PCode;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineShaderStageCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint Stage; public ulong Module; public byte* PName; public nint PSpecializationInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct VertexInputBindingDescription
    {
        public uint Binding; public uint Stride; public uint InputRate;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct VertexInputAttributeDescription
    {
        public uint Location; public uint Binding; public uint Format; public uint Offset;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineVertexInputStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint VertexBindingDescriptionCount;
        public VertexInputBindingDescription* PVertexBindingDescriptions; public uint VertexAttributeDescriptionCount;
        public VertexInputAttributeDescription* PVertexAttributeDescriptions;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineInputAssemblyStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint Topology; public uint PrimitiveRestartEnable;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Viewport
    {
        public float X; public float Y; public float Width; public float Height; public float MinDepth; public float MaxDepth;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect2D
    {
        public int X; public int Y; public uint Width; public uint Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineViewportStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint ViewportCount; public Viewport* PViewports; public uint ScissorCount;
        public Rect2D* PScissors;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineRasterizationStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint DepthClampEnable; public uint RasterizerDiscardEnable;
        public uint PolygonMode; public uint CullMode; public uint FrontFace; public uint DepthBiasEnable; public float DepthBiasConstantFactor;
        public float DepthBiasClamp; public float DepthBiasSlopeFactor; public float LineWidth;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineMultisampleStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint RasterizationSamples; public uint SampleShadingEnable;
        public float MinSampleShading; public nint PSampleMask; public uint AlphaToCoverageEnable; public uint AlphaToOneEnable;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineColorBlendAttachmentState
    {
        public uint BlendEnable; public uint SrcColorBlendFactor; public uint DstColorBlendFactor; public uint ColorBlendOp;
        public uint SrcAlphaBlendFactor; public uint DstAlphaBlendFactor; public uint AlphaBlendOp; public uint ColorWriteMask;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineColorBlendStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint LogicOpEnable; public uint LogicOp; public uint AttachmentCount;
        public PipelineColorBlendAttachmentState* PAttachments; public float B0; public float B1; public float B2; public float B3;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PushConstantRange
    {
        public uint StageFlags; public uint Offset; public uint Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineLayoutCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint SetLayoutCount; public nint PSetLayouts;
        public uint PushConstantRangeCount; public PushConstantRange* PPushConstantRanges;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct GraphicsPipelineCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint StageCount; public PipelineShaderStageCreateInfo* PStages;
        public PipelineVertexInputStateCreateInfo* PVertexInputState; public PipelineInputAssemblyStateCreateInfo* PInputAssemblyState;
        public nint PTessellationState; public PipelineViewportStateCreateInfo* PViewportState;
        public PipelineRasterizationStateCreateInfo* PRasterizationState; public PipelineMultisampleStateCreateInfo* PMultisampleState;
        public nint PDepthStencilState; public PipelineColorBlendStateCreateInfo* PColorBlendState; public nint PDynamicState;
        public ulong Layout; public ulong RenderPass; public uint Subpass; public ulong BasePipelineHandle; public int BasePipelineIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BufferCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public ulong Size; public uint Usage; public uint SharingMode;
        public uint QueueFamilyIndexCount; public nint PQueueFamilyIndices;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CommandPoolCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint QueueFamilyIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CommandBufferAllocateInfo
    {
        public uint SType; public nint PNext; public ulong CommandPool; public uint Level; public uint CommandBufferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct CommandBufferBeginInfo
    {
        public uint SType; public nint PNext; public uint Flags; public nint PInheritanceInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RenderPassBeginInfo
    {
        public uint SType; public nint PNext; public ulong RenderPass; public ulong Framebuffer; public Rect2D RenderArea;
        public uint ClearValueCount; public float* PClearValues;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BufferImageCopy
    {
        public ulong BufferOffset; public uint BufferRowLength; public uint BufferImageHeight;
        public uint AspectMask; public uint MipLevel; public uint BaseArrayLayer; public uint LayerCount;
        public int X; public int Y; public int Z; public uint W; public uint H; public uint D;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SubmitInfo
    {
        public uint SType; public nint PNext; public uint WaitSemaphoreCount; public nint PWaitSemaphores; public nint PWaitDstStageMask;
        public uint CommandBufferCount; public nint* PCommandBuffers; public uint SignalSemaphoreCount; public nint PSignalSemaphores;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct FenceCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags;
    }

    /// <summary>MoltenVK (Vulkan auf Metal), seit A 1.50.0 in den Mac-Paketen mitgeliefert, nur fuer die Messung der Probe.</summary>
    public const string MoltenVk = "libMoltenVK.dylib";

    /// <summary>Name der Vulkan-Bibliothek je System (Mac: ein installiertes Vulkan, sonst das mitgelieferte MoltenVK).</summary>
    public static string[] Bibliotheken()
    {
        if (OperatingSystem.IsWindows())
        {
            return ["vulkan-1.dll"];
        }
        if (OperatingSystem.IsAndroid())
        {
            return ["libvulkan.so"];
        }
        if (OperatingSystem.IsMacOS() || OperatingSystem.IsMacCatalyst())
        {
            return ["libvulkan.1.dylib", MoltenVk];
        }
        return ["libvulkan.so.1", "libvulkan.so"];
    }

    /// <summary>Text aus einem festen char-Feld (bis zur ersten 0).</summary>
    public static string Text(byte* p, int max)
    {
        var n = 0;
        while (n < max && p[n] != 0)
        {
            n++;
        }
        return Encoding.UTF8.GetString(p, n);
    }

    /// <summary>Versionsnummer als Text (Haupt.Neben.Fix).</summary>
    public static string Version(uint v) => $"{v >> 22}.{(v >> 12) & 0x3FF}.{v & 0xFFF}";

    public static uint MachVersion(uint haupt, uint neben) => (haupt << 22) | (neben << 12);
}
