# 🛠️ Ordens de Serviço (WPF + MVVM)

[![ci](https://github.com/AdryannSilvaa/ordens-servico-wpf/actions/workflows/ci.yml/badge.svg)](https://github.com/AdryannSilvaa/ordens-servico-wpf/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet)
![WPF](https://img.shields.io/badge/WPF-MVVM-0078D6?logo=windows)
![SQLite](https://img.shields.io/badge/SQLite-EF%20Core-003B57?logo=sqlite)

Aplicativo **desktop** para assistências técnicas controlarem **ordens de serviço**: abertura, diagnóstico, serviços e peças, fluxo de status, histórico e painel de indicadores.

Feito em **C# / .NET 8 com WPF**, no padrão **MVVM** (CommunityToolkit.Mvvm) e com **Entity Framework Core + SQLite**.

## ✨ Funcionalidades

- Abertura de OS com cliente, equipamento, defeito relatado e previsão de entrega (clientes são reaproveitados pelo nome)
- **Fluxo de status com regras** (máquina de estados): Aberta → Em andamento ⇄ Aguardando peça → Concluída → Entregue, com cancelamento e reabertura
- Não permite **concluir** sem serviços/peças lançados e sem diagnóstico, e não permite **editar** ordem concluída ou entregue
- Lançamento de **serviços e peças**, desconto e cálculo de subtotal/total
- **Histórico** de todas as mudanças de status
- Busca por número, cliente ou equipamento, filtro por status e destaque de **OS atrasadas**
- **Painel** com totais por status, atrasadas e faturamento do mês
- Valores e datas no formato brasileiro (cultura do Windows)

## 🧱 Arquitetura

```
src/
├── OrdensServico.Core/        # sem dependência de WPF → testável em qualquer SO
│   ├── Models/                # Cliente, OrdemServico, ItemOrdem, HistoricoStatus
│   ├── Data/                  # AppDbContext (EF Core + SQLite)
│   ├── Services/              # Regras de negócio e máquina de estados (FluxoStatus)
│   └── ViewModels/            # MainViewModel ([ObservableProperty], [RelayCommand])
└── OrdensServico.Wpf/         # Views em XAML, conversores e inicialização
tests/
└── OrdensServico.Tests/       # xUnit: serviços e ViewModel com SQLite em memória
```

**Por que separar o Core?** No MVVM, a tela (XAML) só faz *binding* com o ViewModel. Como toda a lógica fica no `OrdensServico.Core`, os testes exercitam o ViewModel como se fossem o usuário (preencher campos, executar comandos, conferir a lista) sem abrir nenhuma janela e rodando até no Linux.

## ▶️ Como executar

Requisitos: Windows e [.NET 8 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/OrdensServico.Wpf
```

O banco SQLite é criado automaticamente em `%LOCALAPPDATA%\OrdensServico\ordens.db`.

Você também pode baixar o executável pronto na aba **Actions** → último build → artefato `OrdensServico-win-x64`.

## 🧪 Testes

```bash
dotnet test tests/OrdensServico.Tests
```

O GitHub Actions roda os testes, compila o projeto WPF no Windows e publica o executável a cada push.

## Licença

MIT
