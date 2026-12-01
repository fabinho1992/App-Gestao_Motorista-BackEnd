using FluentAssertions; // ajuste o namespace real
using RotaCerta.Domain.Enums;
using RotaCerta.Domain.Models;
using Xunit;

namespace RotaCerta.Tests.Motoristas
{
    public class MotoristaTests
    {
        private static Motorista CriarMotorista(DateOnly vencimentoCnh) =>
            Motorista.Criar(
                nome: "Fabio Santos",
                cpf: "12345678901",
                email: "fabio@teste.com",
                telefone: "11999999999",
                vencimentoCnh: vencimentoCnh);

        [Fact]
        public void Criar_DeveAtribuirTodosOsCamposCorretamente()
        {
            var vencimento = DateOnly.FromDateTime(DateTime.Today.AddYears(1));

            var motorista = CriarMotorista(vencimento);

            motorista.Nome.Should().Be("Fabio Santos");
            motorista.Cpf.Should().Be("12345678901");
            motorista.Email.Should().Be("fabio@teste.com");
            motorista.Telefone.Should().Be("11999999999");
            motorista.VencimentoCnh.Should().Be(vencimento);
            motorista.Veiculos.Should().BeEmpty();
        }

        [Fact]
        public void CnhVencida_DataNoPassado_DeveRetornarTrue()
        {
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddDays(-1)));

            motorista.CnhVencida().Should().BeTrue();
        }

        [Fact]
        public void CnhVencida_DataHoje_DeveRetornarFalse()
        {
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today));

            motorista.CnhVencida().Should().BeFalse();
        }

        [Fact]
        public void CnhVencida_DataNoFuturo_DeveRetornarFalse()
        {
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddYears(1)));

            motorista.CnhVencida().Should().BeFalse();
        }

        [Fact]
        public void CnhProximaDoVencimento_DentroDoPrazoPadrao_DeveRetornarTrue()
        {
            // vence em 15 dias, prazo padrão de aviso é 30 dias
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddDays(15)));

            motorista.CnhProximaDoVencimento().Should().BeTrue();
        }

        [Fact]
        public void CnhProximaDoVencimento_ForaDoPrazoPadrao_DeveRetornarFalse()
        {
            // vence em 60 dias, prazo padrão de aviso é 30 dias
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddDays(60)));

            motorista.CnhProximaDoVencimento().Should().BeFalse();
        }

        [Theory]
        [InlineData(10, 5, false)]   // vence em 10 dias, aviso de 5 dias -> ainda não está próximo
        [InlineData(5, 10, true)]    // vence em 5 dias, aviso de 10 dias -> está próximo
        [InlineData(0, 30, true)]    // vence hoje -> está próximo
        public void CnhProximaDoVencimento_ComPrazoCustomizado_DeveRespeitarOParametro(
            int diasParaVencer, int diasDeAviso, bool esperado)
        {
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddDays(diasParaVencer)));

            motorista.CnhProximaDoVencimento(diasDeAviso).Should().Be(esperado);
        }

        [Fact]
        public void AdicionarVeiculo_DeveIncluirNaListaDeVeiculos()
        {
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddYears(1)));
            var veiculo = Veiculo.Criar(
            motoristaId: motorista.Id,
            placa: "ABC1D23",
            modelo: "Volvo FH 540",
            ano: 2022,
            tipoCombustivel: TipoCombustivel.Diesel, // ajusta pro nome certo do enum se for diferente
            kmAtual: 150000,
            kmUltimoOleo: 145000,
            dataUltimoOleo: DateOnly.FromDateTime(DateTime.Today.AddMonths(-2)));

            motorista.AdicionarVeiculo(veiculo);

            motorista.Veiculos.Should().ContainSingle().Which.Should().Be(veiculo);
        }

        [Fact]
        public void Atualizar_DeveAlterarTodosOsCamposInformados()
        {
            var motorista = CriarMotorista(DateOnly.FromDateTime(DateTime.Today.AddYears(1)));
            var novoVencimento = DateOnly.FromDateTime(DateTime.Today.AddYears(2));

            motorista.Atualizar(
                nome: "Novo Nome",
                cpf: "99988877766",
                email: "novo@email.com",
                telefone: "11777777777",
                cnh: "12345678900",
                vencimentoCnh: novoVencimento);

            motorista.Nome.Should().Be("Novo Nome");
            motorista.Cpf.Should().Be("99988877766");
            motorista.Email.Should().Be("novo@email.com");
            motorista.Telefone.Should().Be("11777777777");
            motorista.VencimentoCnh.Should().Be(novoVencimento);
        }
    }
}