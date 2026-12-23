using ComponentVault.Lib.Showcase.Cameras;

namespace ComponentVault.Tests.Services;

public class PhotoFramesTests
{
    [Fact]
    public void Foto_na_mesma_proporcao_da_moldura_aparece_inteira()
    {
        var box = PhotoFrames.Visible(3000, 4000, 300, 400);
        Assert.Equal(PhotoBox.Whole, box);
    }

    [Fact]
    public void Moldura_quadrada_corta_as_sobras_dos_dois_lados()
    {
        var box = PhotoFrames.Visible(3000, 4000, 300, 300);
        Assert.Equal(new PhotoBox(0, 0.125, 1, 0.75), box);
    }

    [Fact]
    public void Foto_deitada_com_a_tela_travada_em_pe_usa_a_moldura_deitada()
    {
        var box = PhotoFrames.Visible(4000, 3000, 300, 400);
        Assert.Equal(PhotoBox.Whole, box);
    }

    [Fact]
    public void Guia_sai_no_lugar_certo_dentro_da_foto_cortada()
    {
        var visible = PhotoFrames.Visible(3000, 4000, 300, 300);
        var box = PhotoFrames.Inside(visible, new PhotoBox(0.1, 0.1, 0.8, 0.8));
        Assert.Equal(0.1, box.X, 6);
        Assert.Equal(0.2, box.Y, 6);
        Assert.Equal(0.8, box.Width, 6);
        Assert.Equal(0.6, box.Height, 6);
    }

    [Theory]
    [InlineData(300, 400)]
    [InlineData(800, 300)]
    public void Guia_de_documento_mantem_a_proporcao_e_cabe(double width, double height)
    {
        var box = PhotoFrames.Guide(width, height, 85.6 / 54, 0.06);
        Assert.Equal(85.6 / 54, box.Width * width / (box.Height * height), 4);
        Assert.InRange(box.X, 0.01, 0.5);
        Assert.InRange(box.Y, 0.01, 0.5);
        Assert.Equal(1, box.X * 2 + box.Width, 6);
    }

    [Theory]
    [InlineData(0, 1, 0, 0d)]
    [InlineData(1, 0, 0, 0d)]
    [InlineData(0, -1, 0, 0d)]
    [InlineData(0.0872, 0.9962, 0, 5d)]
    [InlineData(-0.0872, 0.9962, 0, -5d)]
    public void Nivel_vale_em_pe_deitado_e_de_cabeca_para_baixo(double x, double y, double z, double expected) =>
        Assert.Equal(expected, PhotoFrames.Tilt(x, y, z)!.Value, 1);

    [Fact]
    public void Nivel_some_com_o_aparelho_virado_para_cima() => Assert.Null(PhotoFrames.Tilt(0.05, 0.1, 0.99));

    [Fact]
    public void Resolucao_e_a_maior_em_4_por_3_ate_o_limite()
    {
        var best = PhotoFrames.BestSize([(4000, 3000), (3840, 2160), (3264, 2448), (1920, 1080), (640, 480)]);
        Assert.Equal((3264d, 2448d), best);
        Assert.Null(PhotoFrames.BestSize([(1920, 1080)]));
    }
}
