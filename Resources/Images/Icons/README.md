# 🎨 Banco de Ícones - NFCe Scanner App

Este diretório contém todos os ícones personalizados do aplicativo NFCe Scanner, criados especificamente para o tema de notas fiscais eletrônicas.

## 📁 Ícones Disponíveis

### 🔍 **qr_scanner.svg**
- **Uso**: Scanner de QR Code
- **Cores**: Azul (#3b82f6, #1e40af) com linha verde (#10b981)
- **Contexto**: Tela principal de escaneamento

### 📄 **invoice.svg**
- **Uso**: Representação de nota fiscal
- **Cores**: Branco/cinza com cabeçalho azul (#1e40af)
- **Contexto**: Listas de notas, detalhes de documentos

### 🛒 **shopping_cart.svg**
- **Uso**: Carrinho de compras/itens
- **Cores**: Verde (#10b981, #059669)
- **Contexto**: Lista de produtos, resumo de compras

### 📊 **analytics.svg**
- **Uso**: Análises e relatórios
- **Cores**: Roxo (#8b5cf6, #7c3aed) com linha amarela (#f59e0b)
- **Contexto**: Tela de estatísticas, gráficos

### 💰 **money.svg**
- **Uso**: Valores monetários
- **Cores**: Verde (#10b981, #059669)
- **Contexto**: Totais, valores, resumos financeiros

### ⚙️ **settings.svg**
- **Uso**: Configurações do app
- **Cores**: Cinza (#6b7280, #4b5563)
- **Contexto**: Menu de configurações

### 🕒 **history.svg**
- **Uso**: Histórico de notas
- **Cores**: Amarelo (#f59e0b, #d97706) com seta vermelha (#ef4444)
- **Contexto**: Lista de notas anteriores

### 📷 **camera.svg**
- **Uso**: Câmera/captura
- **Cores**: Cinza escuro (#1f2937, #374151) com frame verde (#10b981)
- **Contexto**: Botão de câmera, captura de QR

## 🎨 Paleta de Cores Padrão

```css
/* Cores Principais */
--primary-blue: #1e40af
--secondary-blue: #3b82f6
--success-green: #10b981
--warning-yellow: #f59e0b
--error-red: #ef4444
--neutral-gray: #6b7280

/* Gradientes */
--blue-gradient: linear-gradient(135deg, #1e3a8a, #3b82f6)
--green-gradient: linear-gradient(135deg, #10b981, #059669)
--purple-gradient: linear-gradient(135deg, #8b5cf6, #7c3aed)
```

## 📐 Especificações Técnicas

- **Formato**: SVG (Scalable Vector Graphics)
- **Tamanho**: 24x24px (viewBox padrão)
- **Compatibilidade**: .NET MAUI, XAML
- **Otimização**: Vetorial, redimensionável sem perda de qualidade

## 🔧 Como Usar

### Em XAML:
```xml
<Image Source="Icons/qr_scanner.svg" 
       WidthRequest="24" 
       HeightRequest="24" />
```

### Em C#:
```csharp
var icon = new Image
{
    Source = "Icons/invoice.svg",
    WidthRequest = 32,
    HeightRequest = 32
};
```

## 🎯 Diretrizes de Design

1. **Consistência**: Todos os ícones seguem o mesmo estilo visual
2. **Legibilidade**: Contrastes adequados para diferentes temas
3. **Escalabilidade**: Funcionam bem em diferentes tamanhos
4. **Contexto**: Cores relacionadas à função do ícone
5. **Acessibilidade**: Compatível com temas claro/escuro

## 🔄 Atualizações

- **v1.0**: Conjunto inicial de 8 ícones temáticos
- **Próximas**: Ícones para categorias de produtos, status de sincronização

---

**Criado para**: NFCe Scanner App  
**Tema**: Notas Fiscais Eletrônicas  
**Data**: Outubro 2024
