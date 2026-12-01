using FluentAssertions;
using Moq;
using RotaCerta.Application.MotoristaHandler.Commands.CriarMotorista;
using RotaCerta.Domain.Common;
using RotaCerta.Domain.Common.Interfaces;
using RotaCerta.Domain.Models;
using RotaCerta.Domain.ModelsAuthentication;
using RotaCerta.Domain.Services.IAuthService;
using System.Timers;
using Xunit;

namespace RotaCerta.Tests.Motoristas
{
    public class CriarMotoristaHandlerTests
    {
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly Mock<IMotoristaRepository> _motoristaRepositoryMock;
        private readonly Mock<IAssinaturaRepository> _assinaturaRepositoryMock;
        private readonly Mock<ICreateUser> _createUserMock;
        private readonly CriarMotoristaHandler _handler;

        public CriarMotoristaHandlerTests()
        {
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _motoristaRepositoryMock = new Mock<IMotoristaRepository>();
            _assinaturaRepositoryMock = new Mock<IAssinaturaRepository>();
            _createUserMock = new Mock<ICreateUser>();

            _unitOfWorkMock.Setup(u => u.MotoristaRepository).Returns(_motoristaRepositoryMock.Object);
            _unitOfWorkMock.Setup(u => u.AssinaturaRepository).Returns(_assinaturaRepositoryMock.Object);

            _handler = new CriarMotoristaHandler(_unitOfWorkMock.Object, _createUserMock.Object);
        }

        private static CriarMotoristaCommand CommandValido() => new(
            Nome: "Fabio Santos",
            Cpf: "12345678901",
            telefone: "11999999999",
            vencimentoCnh: DateOnly.FromDateTime(DateTime.Today.AddYears(1)),
            Email: "fabio@teste.com",
            senha: "Senha@123");

        [Fact]
        public async Task Handle_DadosValidos_DeveCriarMotoristaComSucesso()
        {
            // Arrange
            var command = CommandValido();

            _motoristaRepositoryMock
                .Setup(r => r.GetByCpfAsync(command.Cpf, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Motorista?)null);

            _motoristaRepositoryMock
                .Setup(r => r.GetByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Motorista?)null);

            _createUserMock
                .Setup(c => c.CreateUserAsync(It.IsAny<RegisterUser>()))
                .ReturnsAsync(new ResponseIdentityCreate { Status = "Ok", Message = "Usuário criado com sucesso." });

            // Act
            var result = await _handler.Handle(command, CancellationToken.None);

            // Assert
            result.IsSuccess.Should().BeTrue();
            result.Data.Should().NotBe(Guid.Empty);

            _motoristaRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Motorista>(), It.IsAny<CancellationToken>()), Times.Once);
            _assinaturaRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Assinatura>(), It.IsAny<CancellationToken>()), Times.Once);
            _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task Handle_NomeVazio_DeveRetornarErroENaoDeveAcessarRepositorio()
        {
            var command = CommandValido() with { Nome = "" };

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Nome é obrigatório.");

            _motoristaRepositoryMock.Verify(r => r.GetByCpfAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
            _createUserMock.Verify(c => c.CreateUserAsync(It.IsAny<RegisterUser>()), Times.Never);
        }

        [Theory]
        [InlineData("123")]
        [InlineData("")]
        [InlineData(null)]
        public async Task Handle_CpfInvalido_DeveRetornarErro(string? cpfInvalido)
        {
            var command = CommandValido() with { Cpf = cpfInvalido! };

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("CPF inválido. Informe os 11 dígitos do CPF.");
        }

        [Theory]
        [InlineData("emailinvalido.com")]
        [InlineData("")]
        public async Task Handle_EmailInvalido_DeveRetornarErro(string emailInvalido)
        {
            var command = CommandValido() with { Email = emailInvalido };

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Email inválido.");
        }

        [Fact]
        public async Task Handle_CnhVencida_DeveRetornarErro()
        {
            var command = CommandValido() with
            {
                vencimentoCnh = DateOnly.FromDateTime(DateTime.Today.AddDays(-1))
            };

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("CNH vencida. Informe uma CNH com validade futura.");
        }

        [Fact]
        public async Task Handle_TelefoneVazio_DeveRetornarErro()
        {
            var command = CommandValido() with { telefone = "" };

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Telefone é obrigatório.");
        }

        [Fact]
        public async Task Handle_CpfJaCadastrado_DeveRetornarErroENaoDeveCriarUsuario()
        {
            var command = CommandValido();

            _motoristaRepositoryMock
                .Setup(r => r.GetByCpfAsync(command.Cpf, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Motorista.Criar("Outro Nome", command.Cpf, "outro@email.com", "11888888888",
                    DateOnly.FromDateTime(DateTime.Today.AddYears(1))));

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("CPF já cadastrado.");

            _createUserMock.Verify(c => c.CreateUserAsync(It.IsAny<RegisterUser>()), Times.Never);
        }

        [Fact]
        public async Task Handle_EmailJaCadastrado_DeveRetornarErroENaoDeveCriarUsuario()
        {
            var command = CommandValido();

            _motoristaRepositoryMock
                .Setup(r => r.GetByCpfAsync(command.Cpf, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Motorista?)null);

            _motoristaRepositoryMock
                .Setup(r => r.GetByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Motorista.Criar("Outro Nome", "99988877766", command.Email, "11888888888",
                    DateOnly.FromDateTime(DateTime.Today.AddYears(1))));

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Email já cadastrado.");

            _createUserMock.Verify(c => c.CreateUserAsync(It.IsAny<RegisterUser>()), Times.Never);
        }

        [Fact]
        public async Task Handle_FalhaAoCriarUsuarioNoIdentity_DeveRetornarErroENaoDevePersistirMotorista()
        {
            var command = CommandValido();

            _motoristaRepositoryMock
                .Setup(r => r.GetByCpfAsync(command.Cpf, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Motorista?)null);

            _motoristaRepositoryMock
                .Setup(r => r.GetByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
                .ReturnsAsync((Motorista?)null);

            _createUserMock
                .Setup(c => c.CreateUserAsync(It.IsAny<RegisterUser>()))
                .ReturnsAsync(new ResponseIdentityCreate { Status = "Erro", Message = "Erro ao criar usuário: senha fraca." });

            var result = await _handler.Handle(command, CancellationToken.None);

            result.IsSuccess.Should().BeFalse();
            result.Message.Should().Be("Erro ao criar usuário: senha fraca.");

            _motoristaRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Motorista>(), It.IsAny<CancellationToken>()), Times.Never);
            _unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Never);
        }
    }
}