using System.IO;
using JoyOrder.App.Models;

namespace JoyOrder.App.Services;

public static class PeHeaderInspector
{
    public static BinaryArchitecture DetectArchitecture(string exePath)
    {
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            return BinaryArchitecture.Unknown;

        try
        {
            using var fs = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var br = new BinaryReader(fs);

            if (fs.Length < 0x40) return BinaryArchitecture.Unknown;

            // DOS header "MZ"
            ushort mz = br.ReadUInt16();
            if (mz != 0x5A4D) return BinaryArchitecture.Unknown;

            fs.Seek(0x3C, SeekOrigin.Begin);
            int peOffset = br.ReadInt32();
            if (peOffset < 0 || peOffset + 24 > fs.Length) return BinaryArchitecture.Unknown;

            fs.Seek(peOffset, SeekOrigin.Begin);
            uint peSig = br.ReadUInt32();
            if (peSig != 0x00004550) return BinaryArchitecture.Unknown; // "PE\0\0"

            ushort machine = br.ReadUInt16();
            ushort numSections = br.ReadUInt16();
            fs.Seek(12, SeekOrigin.Current); // TimeDateStamp, PointerToSymbolTable, NumberOfSymbols
            ushort optHeaderSize = br.ReadUInt16();
            fs.Seek(2, SeekOrigin.Current); // Characteristics

            if (machine == 0x8664)
                return BinaryArchitecture.X64;

            if (machine == 0x014C)
            {
                // Check if it's a .NET AnyCPU binary running as 64-bit on 64-bit Windows
                if (Environment.Is64BitOperatingSystem && optHeaderSize >= 224)
                {
                    long optStart = fs.Position;
                    ushort magic = br.ReadUInt16();
                    if (magic == 0x010B) // PE32
                    {
                        // DataDirectory[14] = CLR Runtime Header (offset 208 in PE32 optional header)
                        fs.Seek(optStart + 208, SeekOrigin.Begin);
                        uint clrRva = br.ReadUInt32();
                        uint clrSize = br.ReadUInt32();
                        if (clrRva != 0 && clrSize >= 16)
                        {
                            // Map RVA to file offset using section table
                            fs.Seek(optStart + optHeaderSize, SeekOrigin.Begin);
                            for (int i = 0; i < numSections; i++)
                            {
                                fs.Seek(8, SeekOrigin.Current); // Name
                                uint virtualSize = br.ReadUInt32();
                                uint virtualAddr = br.ReadUInt32();
                                uint rawSize = br.ReadUInt32();
                                uint rawPtr = br.ReadUInt32();
                                fs.Seek(16, SeekOrigin.Current); // relocs/lines/chars

                                uint span = Math.Max(virtualSize, rawSize);
                                if (clrRva >= virtualAddr && clrRva < virtualAddr + span)
                                {
                                    long clrFileOffset = rawPtr + (clrRva - virtualAddr);
                                    if (clrFileOffset + 20 <= fs.Length)
                                    {
                                        fs.Seek(clrFileOffset + 16, SeekOrigin.Begin);
                                        uint corFlags = br.ReadUInt32();
                                        bool ilOnly = (corFlags & 0x00000001) != 0;
                                        bool req32 = (corFlags & 0x00000002) != 0;
                                        bool pref32 = (corFlags & 0x00020000) != 0;
                                        if (ilOnly && !req32 && !pref32)
                                        {
                                            return BinaryArchitecture.X64;
                                        }
                                    }
                                    break;
                                }
                            }
                        }
                    }
                }
                return BinaryArchitecture.X86;
            }

            return BinaryArchitecture.Unknown;
        }
        catch
        {
            return BinaryArchitecture.Unknown;
        }
    }
}
