using ComponentVault.Lib.Controls;
using ComponentVault.Lib.Showcase.Forms;
using Microsoft.Extensions.Time.Testing;

namespace ComponentVault.Tests.Services;

/// <summary>Formulário: máscaras, regras de cada campo e a ViewModel do cadastro, tudo sem tela.</summary>
public class FormTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);

    private static FakeTimeProvider Clock() => new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));

    // ----- Máscara -----

    [Theory]
    [InlineData("1", "1")]
    [InlineData("123", "123")]
    [InlineData("1234", "123.4")]
    [InlineData("52998224725", "529.982.247-25")]
    [InlineData("529.982.247-25", "529.982.247-25")]
    [InlineData(" 529 982 247 25 999", "529.982.247-25")]
    [InlineData("abc", "")]
    [InlineData(null, "")]
    public void Mascara_de_cpf_aceita_digitado_e_colado(string? typed, string expected) =>
        Assert.Equal(expected, TextMask.Cpf.Apply(typed));

    [Theory]
    [InlineData("1133", "(11) 33")]
    [InlineData("1133334444", "(11) 3333-4444")]
    [InlineData("119", "(11) 9")]
    [InlineData("1198765", "(11) 98765")]
    [InlineData("11987654321", "(11) 98765-4321")]
    [InlineData("+55 11 98765-4321", "(11) 98765-4321")]
    [InlineData("011 98765-4321", "(11) 98765-4321")]
    [InlineData("55987654321", "(55) 98765-4321")]
    public void Mascara_de_telefone_serve_para_fixo_e_celular(string typed, string expected) =>
        Assert.Equal(expected, TextMask.Phone.Apply(typed));

    [Theory]
    [InlineData("11222333000", "112.223.330-00")]
    [InlineData("11222333000181", "11.222.333/0001-81")]
    [InlineData("12abc34501de35", "12.ABC.345/01DE-35")]
    public void Mascara_vira_cnpj_quando_passa_de_cpf_ou_tem_letra(string typed, string expected) =>
        Assert.Equal(expected, TextMask.CpfOrCnpj.Apply(typed));

    [Theory]
    [InlineData("4111111111111111", "4111 1111 1111 1111")]
    [InlineData("378282246310005", "3782 822463 10005")]
    public void Mascara_do_cartao_segue_a_bandeira(string typed, string expected) =>
        Assert.Equal(expected, TextMask.Card.Apply(typed));

    [Theory]
    [InlineData("123", "1234", "123.4", 5)]             // no fim
    [InlineData("123.4", "123.", "123", 3)]             // apagar: o ponto vai junto
    [InlineData("529.982", "5279.982", "527.998.2", 3)] // número novo no meio
    [InlineData("529.982.2", "529982.2", "529.982.2", 3)] // apagou só o ponto: o cursor pula para antes dele
    [InlineData("529.982", "29.982", "299.82", 0)]      // apagou o primeiro
    [InlineData("", "529.982.247-25", "529.982.247-25", 14)] // colou tudo
    public void Cursor_fica_onde_a_pessoa_estava(string before, string after, string text, int cursor) =>
        Assert.Equal((text, cursor), TextMask.Cpf.Edit(before, after));

    [Fact]
    public void Colar_telefone_com_mais_55_poe_o_cursor_no_fim() =>
        Assert.Equal(("(11) 98765-4321", 15), TextMask.Phone.Edit("", "+55 11 98765-4321"));

    [Fact]
    public void Mascara_diz_quando_esta_completa()
    {
        Assert.True(TextMask.Cep.IsComplete("01310100"));
        Assert.False(TextMask.Cep.IsComplete("0131010"));
        Assert.Equal("01310100", TextMask.Cep.Clean("01310-100"));
    }

    [Fact]
    public void Mascara_no_xaml_aceita_nome_pronto_ou_desenho()
    {
        var converter = new TextMaskConverter();
        Assert.Same(TextMask.Cpf, converter.ConvertFromInvariantString("Cpf"));
        Assert.Equal("ABC-1D23", ((TextMask)converter.ConvertFromInvariantString("AAA-0*00")!).Apply("abc1d23"));
    }

    // ----- Regras -----

    [Theory]
    [InlineData("529.982.247-25", null)]
    [InlineData("52998224725", null)]
    [InlineData("111.444.777-35", null)]
    [InlineData("529.982.247-2", "Falta 1 número.")]
    [InlineData("529", "Faltam 8 números.")]
    [InlineData("111.111.111-11", "Esse CPF não existe.")]
    [InlineData("529.982.247-24", "O CPF não confere. Veja se trocou algum número.")]
    [InlineData("592.982.247-25", "O CPF não confere. Veja se trocou algum número.")]
    public void Cpf_confere_os_dois_digitos(string text, string? problem) => Assert.Equal(problem, FormRules.Cpf(text));

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("12.ABC.345/01DE-35", true)] // exemplo da Receita Federal para o CNPJ com letras
    [InlineData("12.abc.345/01de-35", true)]
    [InlineData("11.222.333/0001-82", false)]
    [InlineData("12.ABC.345/01DE-36", false)]
    [InlineData("12.ABC.345/01DE-3A", false)]
    [InlineData("00.000.000/0000-00", false)]
    public void Cnpj_aceita_o_formato_novo_com_letras(string text, bool valid)
    {
        Assert.Equal(valid, FormRules.Cnpj(text) is null);
        Assert.Equal(valid, FormRules.CpfOrCnpj(text) is null);
    }

    [Theory]
    [InlineData("(11) 98765-4321", null)]
    [InlineData("(11) 3333-4444", "Celular começa com 9 depois do DDD.")]
    [InlineData("(11) 98765-432", "Falta 1 número.")]
    [InlineData("(20) 9", "O DDD 20 não existe.")]
    public void Celular_confere_ddd_e_nono_digito(string text, string? problem) => Assert.Equal(problem, FormRules.Mobile(text));

    [Fact]
    public void Telefone_aceita_fixo()
    {
        Assert.Null(FormRules.Phone("(11) 3333-4444"));
        Assert.NotNull(FormRules.Phone("(11) 0333-4444"));
    }

    [Theory]
    [InlineData("01310-100", "SP")]
    [InlineData("22021-001", "RJ")]
    [InlineData("70150-900", "DF")]
    [InlineData("72800-000", "GO")]
    [InlineData("69301-000", "RR")]
    [InlineData("69401-000", "AM")]
    [InlineData("99999-999", "RS")]
    [InlineData("00999-000", null)]
    [InlineData("0131", null)]
    public void Cep_diz_o_estado(string cep, string? state) => Assert.Equal(state, FormRules.StateOfCep(cep));

    [Theory]
    [InlineData("ana@example.com", null)]
    [InlineData("ana@empresa.com.br", null)]
    [InlineData("ana", "Falta o @.")]
    [InlineData("@gmail.com", "Falta o nome antes do @.")]
    [InlineData("ana@", "Falta o endereço depois do @.")]
    [InlineData("ana@gmail", "Falta o final, como .com ou .com.br.")]
    [InlineData("ana@gmail.c", "Falta o final, como .com ou .com.br.")]
    [InlineData("ana@@gmail.com", "Tem mais de um @.")]
    [InlineData("ana @gmail.com", "E-mail não tem espaço.")]
    public void Email_diz_o_que_falta(string text, string? problem) => Assert.Equal(problem, FormRules.Email(text));

    [Theory]
    [InlineData("ana@gmial.com", "ana@gmail.com")]
    [InlineData("ana@gmail.con", "ana@gmail.com")]
    [InlineData("ana@hotmal.com", "ana@hotmail.com")]
    [InlineData("ana@outlok.com", "ana@outlook.com")]
    [InlineData("ana@gmail.com", null)]
    [InlineData("ana@mail.com", null)]
    [InlineData("ana@example.com", null)]
    [InlineData("ana@", null)]
    public void Email_digitado_errado_ganha_sugestao(string text, string? suggestion) =>
        Assert.Equal(suggestion, FormRules.SuggestEmail(text));

    [Theory]
    [InlineData("14/03/1994", null)]
    [InlineData("23/12/2008", null)] // faz 18 anos hoje
    [InlineData("24/12/2008", "É preciso ter 18 anos ou mais.")]
    [InlineData("31/02/1994", "Essa data não existe.")]
    [InlineData("29/02/2000", null)]
    [InlineData("29/02/2001", "Essa data não existe.")]
    [InlineData("24/12/2026", "Essa data ainda não chegou.")]
    [InlineData("01/01/1890", "Confira o ano.")]
    [InlineData("14/03/19", "Faltam 2 números.")]
    public void Nascimento_confere_a_data_e_a_idade(string text, string? problem) =>
        Assert.Equal(problem, FormRules.BirthDate(text, Today, 18));

    [Theory]
    [InlineData("Ana Prado", null)]
    [InlineData("Ana", "Falta o sobrenome.")]
    [InlineData("Ana P", "Falta o sobrenome.")]
    [InlineData("Ana 2", "Nome não tem número.")]
    public void Nome_pede_sobrenome(string text, string? problem) => Assert.Equal(problem, FormRules.FullName(text));

    [Theory]
    [InlineData("", 0, "Use 8 caracteres ou mais.")]
    [InlineData("abc", 0, "Use 8 caracteres ou mais.")]
    [InlineData("Trilha2026", 3, null)]
    [InlineData("Trilha#2026", 4, null)]
    [InlineData("trilha2026", 2, "Misture letras maiúsculas e minúsculas.")]
    [InlineData("TrilhaBoa", 2, "Inclua um número.")]
    [InlineData("Senha12345!", 1, "Essa é fácil de adivinhar.")]
    public void Senha_diz_o_que_falta(string text, int score, string? problem)
    {
        var check = PasswordCheck.Of(text);
        Assert.Equal((score, problem), (check.Score, check.Problem));
    }

    // ----- Cartão e valor: números de teste publicados pelas operadoras -----

    [Theory]
    [InlineData("4111 1111 1111 1111", CardBrand.Visa, true)]
    [InlineData("5555 5555 5555 4444", CardBrand.Mastercard, true)]
    [InlineData("2223 0031 2200 3222", CardBrand.Mastercard, true)]
    [InlineData("3782 822463 10005", CardBrand.Amex, true)]
    [InlineData("6362 9700 0045 7013", CardBrand.Elo, true)]
    [InlineData("6062 8288 8866 6688", CardBrand.Hipercard, true)]
    [InlineData("4111 1111 1111 1112", CardBrand.Visa, false)]
    [InlineData("4111 1111", CardBrand.Visa, false)]
    [InlineData("9999", CardBrand.Unknown, false)]
    public void Cartao_reconhece_a_bandeira_e_confere(string number, CardBrand brand, bool valid)
    {
        Assert.Equal(brand, CardRules.Brand(number));
        Assert.Equal(valid, CardRules.Number(number) is null);
    }

    [Theory]
    [InlineData("12/26", null)] // vale até o fim do mês
    [InlineData("11/26", "Esse cartão venceu.")]
    [InlineData("13/29", "O mês vai de 01 a 12.")]
    [InlineData("00", "O mês vai de 01 a 12.")]
    [InlineData("08/2", "Use mês e ano, como 08/29.")]
    [InlineData("08/60", "Confira o ano.")]
    [InlineData("08/29", null)]
    public void Validade_vai_ate_o_ultimo_dia_do_mes(string text, string? problem) =>
        Assert.Equal(problem, CardRules.Expiry(text, Today));

    [Fact]
    public void Codigo_do_cartao_tem_quatro_numeros_no_amex()
    {
        Assert.Null(CardRules.Code("123", CardBrand.Visa));
        Assert.NotNull(CardRules.Code("123", CardBrand.Amex));
        Assert.Null(CardRules.Code("1234", CardBrand.Amex));
    }

    [Theory]
    [InlineData("", 0, "0,00")]
    [InlineData("0,005", 5, "0,05")]
    [InlineData("0,051", 51, "0,51")]
    [InlineData("1234567", 1234567, "12.345,67")]
    [InlineData("99999999999", 999999999, "9.999.999,99")]
    public void Valor_entra_pela_direita(string typed, long cents, string shown)
    {
        Assert.Equal(cents, MoneyInput.Cents(typed));
        Assert.Equal(shown, MoneyInput.Format(cents));
    }

    // ----- ViewModel -----

    private static SignUpForm Filled(FakeTimeProvider clock, string email = "marina@example.com")
    {
        var form = new SignUpForm(clock);
        form.FillExampleCommand.Execute(null);
        clock.Advance(SignUpServer.SearchTime);
        form.Email = email;
        return form;
    }

    [Fact]
    public void Formulario_vazio_ja_nasce_com_tudo_pendente()
    {
        var form = new SignUpForm(Clock());
        Assert.True(form.HasErrors);
        Assert.Equal((0, form.Total), (form.Ready, form.Pending.Count));
        Assert.Equal("Informe o CPF.", form.FirstError(nameof(form.Cpf)));
        Assert.Equal("É preciso aceitar os termos.", form.FirstError(nameof(form.Terms)));
    }

    [Fact]
    public void Cada_campo_certo_conta_no_progresso_e_avisa_a_tela()
    {
        var form = new SignUpForm(Clock());
        var changed = new List<string?>();
        form.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
        form.Cpf = "529.982.247-25";
        Assert.Equal(1, form.Ready);
        Assert.Contains(nameof(form.Progress), changed);
        form.Cpf = "529.982.247-24";
        Assert.Equal(0, form.Ready);
    }

    [Fact]
    public async Task Exemplo_preenche_tudo_e_o_cep_traz_a_rua()
    {
        var clock = Clock();
        var form = Filled(clock);
        await form.FindAddressCommand.ExecutionTask!;
        Assert.Equal(("Avenida Paulista", "São Paulo, SP"), (form.Street, form.City));
        Assert.Empty(form.Pending);
        Assert.False(form.HasErrors);
    }

    [Fact]
    public async Task Trocar_o_cep_no_meio_da_busca_fica_com_o_ultimo()
    {
        var clock = Clock();
        var form = new SignUpForm(clock) { Cep = "01310-100" };
        var first = form.FindAddressCommand.ExecutionTask!;
        form.Cep = "22021-001";
        var second = form.FindAddressCommand.ExecutionTask!;
        clock.Advance(SignUpServer.SearchTime);
        await Task.WhenAll(first, second);
        Assert.Equal("Avenida Atlântica", form.Street);
    }

    [Fact]
    public void Mudar_a_senha_confere_a_confirmacao_de_novo()
    {
        var form = new SignUpForm(Clock()) { Password = "Trilha#2026", Confirmation = "Trilha#2026" };
        Assert.Null(form.FirstError(nameof(form.Confirmation)));
        form.Password = "Trilha#2027";
        Assert.Equal("As senhas estão diferentes.", form.FirstError(nameof(form.Confirmation)));
    }

    [Fact]
    public async Task Envio_certo_conclui()
    {
        var clock = Clock();
        var form = Filled(clock);
        await form.FindAddressCommand.ExecutionTask!;
        var sending = form.SendCommand.ExecuteAsync(null);
        Assert.True(form.SendCommand.IsRunning);
        Assert.True(form.SendCancelCommand.CanExecute(null));
        clock.Advance(SignUpServer.SendTime);
        await sending;
        Assert.True(form.IsDone);
        Assert.False(form.SendCancelCommand.CanExecute(null));
    }

    [Fact]
    public async Task Cancelar_para_o_envio_e_mantem_os_dados()
    {
        var clock = Clock();
        var form = Filled(clock);
        await form.FindAddressCommand.ExecutionTask!;
        var sending = form.SendCommand.ExecuteAsync(null);
        form.SendCancelCommand.Execute(null);
        await sending;
        Assert.False(form.IsDone);
        Assert.Equal("Envio cancelado. Nada foi criado.", form.Failure);
        Assert.Equal("Marina Alves Prado", form.Name);
    }

    [Fact]
    public async Task Email_recusado_pelo_servidor_vira_erro_do_campo()
    {
        var clock = Clock();
        var form = Filled(clock, SignUpServer.TakenEmail);
        await form.FindAddressCommand.ExecutionTask!;
        var sending = form.SendCommand.ExecuteAsync(null);
        clock.Advance(SignUpServer.SendTime);
        await sending;
        Assert.Equal([nameof(form.Email)], form.Pending);
        Assert.Equal("Esse e-mail já tem cadastro.", form.FirstError(nameof(form.Email)));
        form.Email = "outro@example.com";
        Assert.Empty(form.Pending);
    }

    [Fact]
    public async Task Sem_rede_avisa_e_deixa_tentar_de_novo()
    {
        var clock = Clock();
        var form = Filled(clock, SignUpServer.OfflineEmail);
        await form.FindAddressCommand.ExecutionTask!;
        var sending = form.SendCommand.ExecuteAsync(null);
        clock.Advance(SignUpServer.SendTime);
        await sending;
        Assert.StartsWith("Sem conexão", form.Failure);
        Assert.True(form.SendCommand.CanExecute(null));
    }

    [Fact]
    public async Task Enviar_com_erro_nao_chama_o_servidor()
    {
        var form = new SignUpForm(Clock());
        await form.SendCommand.ExecuteAsync(null); // terminaria só com o relógio andando
        Assert.False(form.IsDone);
        Assert.Null(form.Failure);
    }

    [Fact]
    public void Limpar_volta_ao_comeco()
    {
        var form = Filled(Clock());
        form.ClearCommand.Execute(null);
        Assert.Equal(0, form.Ready);
        Assert.Equal("", form.Street);
    }

    [Fact]
    public void O_que_falta_vira_frase()
    {
        var form = new SignUpForm(Clock());
        Assert.Equal("Faltam nome, CPF e mais 10.", form.PendingText);
        form.FillExampleCommand.Execute(null);
        (form.Street, form.City) = ("Rua A", "São Paulo, SP");
        Assert.Equal("Tudo certo para enviar.", form.PendingText);
        form.Terms = false;
        Assert.Equal("Falta termos.", form.PendingText);
        form.Cpf = "";
        Assert.Equal("Faltam CPF e termos.", form.PendingText);
    }

    // ----- Exemplos do MVVM Toolkit -----

    [Fact]
    public void Nome_de_usuario_mostra_todos_os_erros_de_uma_vez()
    {
        var form = new UserNameForm { UserName = "Ana" };
        Assert.Equal("Use 4 caracteres ou mais.\nSó letras minúsculas, números e _.", form.Problems);
        form.UserName = "admin";
        Assert.Equal("Esse nome é reservado.", form.Problems);
        form.UserName = "ana_prado";
        Assert.Equal("", form.Problems);
    }

    [Fact]
    public void Botao_so_habilita_com_os_dois_campos_certos()
    {
        var form = new ContactForm();
        var asked = 0;
        form.SaveCommand.CanExecuteChanged += (_, _) => asked++;
        Assert.False(form.SaveCommand.CanExecute(null));
        form.Cpf = "529.982.247-25";
        Assert.False(form.SaveCommand.CanExecute(null));
        form.Mobile = "(11) 98765-4321";
        Assert.True(form.SaveCommand.CanExecute(null));
        Assert.Equal(2, asked);
        form.Cpf = "529.982.247-2";
        Assert.False(form.SaveCommand.CanExecute(null));
    }

    private static async Task Run(FakeTimeProvider clock, Task task)
    {
        while (!task.IsCompleted)
        {
            clock.Advance(TimeSpan.FromMilliseconds(150));
            await Task.Yield();
        }
        await task;
    }

    [Fact]
    public async Task Envio_cancelado_volta_ao_zero_e_deixa_enviar_de_novo()
    {
        var clock = Clock();
        var form = new UploadForm(clock);
        var sending = form.SendCommand.ExecuteAsync(null);
        clock.Advance(TimeSpan.FromMilliseconds(150));
        Assert.False(form.SendCommand.CanExecute(null)); // tocar duas vezes não envia duas vezes
        form.SendCancelCommand.Execute(null);
        await sending;
        Assert.Equal((0d, "Cancelado. Nada foi enviado."), (form.Progress, form.Status));
        await Run(clock, form.SendCommand.ExecuteAsync(null));
        Assert.Equal((1d, "Enviado."), (form.Progress, form.Status));
    }

    [Fact]
    public async Task Envio_que_cai_funciona_na_segunda_tentativa()
    {
        var clock = Clock();
        var form = new UploadForm(clock) { FailsFirst = true };
        await Run(clock, form.SendCommand.ExecuteAsync(null));
        Assert.StartsWith("A conexão caiu", form.Status);
        await Run(clock, form.SendCommand.ExecuteAsync(null));
        Assert.Equal("Enviado.", form.Status);
    }

    [Fact]
    public void Regra_entre_dois_campos_confere_os_dois()
    {
        var form = new PriceRangeForm();
        Assert.False(form.HasErrors);
        form.Minimum = "300";
        Assert.Equal("Passou do máximo.", form.GetErrors(nameof(form.Minimum)).Single().ErrorMessage);
        Assert.Equal("Ficou abaixo do mínimo.", form.GetErrors(nameof(form.Maximum)).Single().ErrorMessage);
        form.Maximum = "400";
        Assert.False(form.HasErrors);
    }

    [Fact]
    public void TrySetProperty_guarda_o_ultimo_valor_certo()
    {
        var form = new QuantityForm();
        Assert.Equal("De 1 a 10 por pedido.", form.Try("40"));
        Assert.Equal(2, form.Quantity);
        Assert.Null(form.Try("7"));
        Assert.Equal(7, form.Quantity);
        Assert.NotNull(form.Try("abc"));
    }

    [Fact]
    public void Conferir_tudo_e_apagar_os_erros()
    {
        var form = new ReviewForm();
        Assert.False(form.HasErrors);
        form.ReviewCommand.Execute(null);
        Assert.Equal("2 erros.", form.Status);
        form.ForgetCommand.Execute(null);
        Assert.False(form.HasErrors);
        Assert.Equal("ana@gmail", form.Email);
    }

    // As notas da tela dizem o que cada atributo aceita: aqui se confere que é verdade.
    [Theory]
    [InlineData("[EmailAddress]", true)]
    [InlineData("[Phone]", true)]
    [InlineData("[Url]", false)]
    [InlineData("[CreditCard]", true)]
    [InlineData("[StringLength", false)]
    [InlineData("[Range", false)]
    [InlineData("[RegularExpression", true)]
    [InlineData("[AllowedValues", false)]
    [InlineData("[Base64String]", true)]
    public void Atributo_do_dotnet_responde_como_a_nota_diz(string code, bool accepted)
    {
        var sample = AnnotationSample.All.Single(s => s.Code.StartsWith(code));
        Assert.Equal(accepted, sample.Accepts(sample.Example));
        Assert.Equal(!code.StartsWith("[AllowedValues"), sample.Accepts(""));
    }

    [Fact]
    public void Range_com_letras_so_recusa() =>
        Assert.False(AnnotationSample.All.Single(s => s.Code.StartsWith("[Range")).Accepts("abc"));

    [Fact]
    public void Trocar_a_bandeira_confere_o_codigo_de_novo()
    {
        var form = new CardForm(Clock()) { Number = "4111 1111 1111 1111", Code = "123", Holder = "Marina", Expiry = "08/29" };
        Assert.False(form.HasErrors);
        form.Number = "3782 822463 10005";
        Assert.Equal(CardBrand.Amex, form.Brand);
        Assert.Equal("São 4 números.", form.GetErrors(nameof(form.Code)).Single().ErrorMessage);
    }

    [Fact]
    public async Task Pagamento_diz_se_foi_ou_se_cancelaram()
    {
        var clock = Clock();
        var form = new CardForm(clock);
        var paying = form.PayCommand.ExecuteAsync(null);
        form.PayCancelCommand.Execute(null);
        await paying;
        Assert.False(await (Task<bool>)form.PayCommand.ExecutionTask!);
    }
}
