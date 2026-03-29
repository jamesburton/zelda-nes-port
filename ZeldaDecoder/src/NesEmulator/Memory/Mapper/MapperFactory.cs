namespace NesEmulator.Memory.Mapper;

public static class MapperFactory
{
    public static IMapper Create(int mapperNumber, byte[] prgRom, byte[] chrRom)
    {
        return mapperNumber switch
        {
            0 => new NromMapper(prgRom, chrRom),
            1 => new Mmc1Mapper(prgRom, chrRom),
            2 => new UxRomMapper(prgRom, chrRom),
            3 => new CnRomMapper(prgRom, chrRom),
            4 => new Mmc3Mapper(prgRom, chrRom),
            7 => new AxRomMapper(prgRom, chrRom),
            11 => new ColorDreamsMapper(prgRom, chrRom),
            34 => new BnRomMapper(prgRom, chrRom),
            66 => new GxRomMapper(prgRom, chrRom),
            71 => new CamericaMapper(prgRom, chrRom),
            _ => throw new NotSupportedException($"Mapper {mapperNumber} is not supported.")
        };
    }
}
