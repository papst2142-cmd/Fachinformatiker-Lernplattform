using System.Runtime.InteropServices;

namespace Lernplattform.Spiel;

/// <summary>
/// Welle Grafik G4b (A 1.52.0, Weisung P12-684): weitere Strukturen und Werte fuer das Zeichnen ueber Vulkan (eigene Aufrufe ohne
/// Fremdbibliothek, Nico 4a). Aufbau wie in vulkan_core.h (64 Bit).
/// </summary>
internal static unsafe partial class VulkanRoh
{
    // VkStructureType (weitere)
    public const uint StSamplerCreateInfo = 31, StDescriptorSetLayoutCreateInfo = 32, StDescriptorPoolCreateInfo = 33,
        StDescriptorSetAllocateInfo = 34, StWriteDescriptorSet = 35, StPipelineDepthStencilStateCreateInfo = 25,
        StPipelineDynamicStateCreateInfo = 27, StPipelineCacheCreateInfo = 17, StImageMemoryBarrier = 45, StMemoryBarrier = 46,
        StPhysicalDeviceProperties2 = 1000059001, StPhysicalDeviceIdProperties = 1000071004, StExternalMemoryImageCreateInfo = 1000072001,
        StExportMemoryAllocateInfo = 1000072002, StImportMemoryWin32HandleInfo = 1000073000, StMemoryWin32HandleProperties = 1000073002,
        StMemoryGetFdInfo = 1000074002, StMemoryDedicatedAllocateInfo = 1000127001, StAndroidHardwareBufferProperties = 1000129001,
        StAndroidHardwareBufferFormatProperties = 1000129002, StImportAndroidHardwareBufferInfo = 1000129003,
        StExportMetalObjectCreateInfo = 1000311000, StExportMetalObjectsInfo = 1000311001, StExportMetalIoSurfaceInfo = 1000311008,
        StImportMetalIoSurfaceInfo = 1000311009;

    // Formate
    public const uint FmtR8 = 9, FmtRg8 = 16, FmtRgba8 = 37, FmtBgra8 = 44, FmtD16 = 124, FmtX8D24 = 125, FmtD32 = 126, FmtD24S8 = 129,
        FmtBc1Rgb = 131, FmtBc5 = 141, FmtAstc6x6 = 165;

    // Bildlagen (VkImageLayout)
    public const uint LayoutUndefined = 0, LayoutGeneral = 1, LayoutColor = 2, LayoutDepth = 3, LayoutShaderRead = 5, LayoutTransferSrc = 6,
        LayoutTransferDst = 7;

    // Speicher und Puffer
    public const uint MemDeviceLocal = 1, MemHostVisible = 2, MemHostCoherent = 4;
    public const uint BufTransferSrc = 1, BufTransferDst = 2, BufUniform = 0x10, BufIndex = 0x40, BufVertex = 0x80;
    public const uint ImgTransferSrc = 1, ImgTransferDst = 2, ImgSampled = 4, ImgColor = 0x10, ImgDepth = 0x20;
    public const uint FormatSampled = 1, FormatColorAttachment = 0x80, FormatDepthAttachment = 0x200, FormatBlitSrc = 0x400,
        FormatBlitDst = 0x800, FormatFilterLinear = 0x1000;

    // Zugriff und Stufen (Barrieren)
    public const uint AccIndexRead = 2, AccVertexRead = 4, AccUniformRead = 8, AccShaderRead = 0x20, AccColorRead = 0x80, AccColorWrite = 0x100,
        AccDepthRead = 0x200, AccDepthWrite = 0x400, AccTransferRead = 0x800, AccTransferWrite = 0x1000, AccHostRead = 0x2000, AccMemoryRead = 0x8000,
        AccMemoryWrite = 0x10000;
    public const uint StufeTop = 1, StufeVertexInput = 4, StufeVertexShader = 8, StufeFragmentShader = 0x80, StufeEarlyFragment = 0x100,
        StufeLateFragment = 0x200, StufeColorOutput = 0x400, StufeTransfer = 0x1000, StufeBottom = 0x2000, StufeHost = 0x4000, StufeAlle = 0x10000;

    public const uint AspectColor = 1, AspectDepth = 2, AspectStencil = 4;
    public const uint QueueFamilyIgnored = ~0u, QueueFamilyExternal = ~0u - 1, QueueFamilyForeign = ~0u - 2;

    // Handle-Arten fuer geteilten Speicher
    public const uint HandleOpaqueFd = 1, HandleD3d11TextureKmt = 0x10, HandleAndroidBuffer = 0x400;

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorSetLayoutBinding
    {
        public uint Binding; public uint DescriptorType; public uint DescriptorCount; public uint StageFlags; public nint PImmutableSamplers;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorSetLayoutCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint BindingCount; public DescriptorSetLayoutBinding* PBindings;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorPoolSize
    {
        public uint Type; public uint Count;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorPoolCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint MaxSets; public uint PoolSizeCount; public DescriptorPoolSize* PPoolSizes;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorSetAllocateInfo
    {
        public uint SType; public nint PNext; public ulong DescriptorPool; public uint DescriptorSetCount; public ulong* PSetLayouts;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorImageInfo
    {
        public ulong Sampler; public ulong ImageView; public uint ImageLayout;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DescriptorBufferInfo
    {
        public ulong Buffer; public ulong Offset; public ulong Range;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct WriteDescriptorSet
    {
        public uint SType; public nint PNext; public ulong DstSet; public uint DstBinding; public uint DstArrayElement; public uint DescriptorCount;
        public uint DescriptorType; public DescriptorImageInfo* PImageInfo; public DescriptorBufferInfo* PBufferInfo; public nint PTexelBufferView;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SamplerCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint MagFilter; public uint MinFilter; public uint MipmapMode;
        public uint AddressModeU; public uint AddressModeV; public uint AddressModeW; public float MipLodBias; public uint AnisotropyEnable;
        public float MaxAnisotropy; public uint CompareEnable; public uint CompareOp; public float MinLod; public float MaxLod; public uint BorderColor;
        public uint UnnormalizedCoordinates;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct StencilOpState
    {
        public uint FailOp; public uint PassOp; public uint DepthFailOp; public uint CompareOp; public uint CompareMask; public uint WriteMask; public uint Reference;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineDepthStencilStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint DepthTestEnable; public uint DepthWriteEnable; public uint DepthCompareOp;
        public uint DepthBoundsTestEnable; public uint StencilTestEnable; public StencilOpState Front; public StencilOpState Back;
        public float MinDepthBounds; public float MaxDepthBounds;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineDynamicStateCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public uint DynamicStateCount; public uint* PDynamicStates;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PipelineCacheCreateInfo
    {
        public uint SType; public nint PNext; public uint Flags; public nuint InitialDataSize; public nint PInitialData;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImageSubresourceRange
    {
        public uint AspectMask; public uint BaseMipLevel; public uint LevelCount; public uint BaseArrayLayer; public uint LayerCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImageMemoryBarrier
    {
        public uint SType; public nint PNext; public uint SrcAccessMask; public uint DstAccessMask; public uint OldLayout; public uint NewLayout;
        public uint SrcQueueFamilyIndex; public uint DstQueueFamilyIndex; public ulong Image; public ImageSubresourceRange SubresourceRange;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryBarrier
    {
        public uint SType; public nint PNext; public uint SrcAccessMask; public uint DstAccessMask;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BufferCopy
    {
        public ulong SrcOffset; public ulong DstOffset; public ulong Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImageSubresourceLayers
    {
        public uint AspectMask; public uint MipLevel; public uint BaseArrayLayer; public uint LayerCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImageBlit
    {
        public ImageSubresourceLayers SrcSubresource; public int Sx0, Sy0, Sz0, Sx1, Sy1, Sz1;
        public ImageSubresourceLayers DstSubresource; public int Dx0, Dy0, Dz0, Dx1, Dy1, Dz1;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ClearAttachment
    {
        public uint AspectMask; public uint ColorAttachment; public float W0; public float W1; public float W2; public float W3;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ClearRect
    {
        public Rect2D Rect; public uint BaseArrayLayer; public uint LayerCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ExternalMemoryImageCreateInfo
    {
        public uint SType; public nint PNext; public uint HandleTypes;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ExportMemoryAllocateInfo
    {
        public uint SType; public nint PNext; public uint HandleTypes;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryDedicatedAllocateInfo
    {
        public uint SType; public nint PNext; public ulong Image; public ulong Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryGetFdInfo
    {
        public uint SType; public nint PNext; public ulong Memory; public uint HandleType;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImportMemoryWin32HandleInfo
    {
        public uint SType; public nint PNext; public uint HandleType; public nint Handle; public nint Name;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryWin32HandleProperties
    {
        public uint SType; public nint PNext; public uint MemoryTypeBits;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImportAndroidHardwareBufferInfo
    {
        public uint SType; public nint PNext; public nint Buffer;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AndroidHardwareBufferProperties
    {
        public uint SType; public nint PNext; public ulong AllocationSize; public uint MemoryTypeBits;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ImportMetalIoSurfaceInfo
    {
        public uint SType; public nint PNext; public nint IoSurface;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ExportMetalObjectCreateInfo
    {
        public uint SType; public nint PNext; public uint ExportObjectType;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ExportMetalObjectsInfo
    {
        public uint SType; public nint PNext;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct ExportMetalIoSurfaceInfo
    {
        public uint SType; public nint PNext; public ulong Image; public nint IoSurface;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct PhysicalDeviceIdProperties
    {
        public uint SType; public nint PNext; public fixed byte DeviceUuid[16]; public fixed byte DriverUuid[16]; public fixed byte DeviceLuid[8];
        public uint DeviceNodeMask; public uint DeviceLuidValid;
    }
}
