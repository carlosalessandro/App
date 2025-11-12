# 🧪 GUIA DE TESTE - NFC-e REAL DE SANTA CATARINA

## 📱 QR CODE DE TESTE AUTÊNTICO

Este documento contém instruções para testar a integração com a API da SEFAZ usando um exemplo **REAL** de NFC-e de Santa Catarina.

---

## 🔗 QR CODE ORIGINAL

```
https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC
```

---

## 📊 ANÁLISE DO QR CODE

### **Estrutura do Parâmetro `p`**

O parâmetro `p` contém os dados separados por `|`:

```
42251009477652004779651170000401431910501898 | 2 | 1 | 1 | F7B1D144F992A290EE192C870B5F362A546D63FC
        [Chave de Acesso - 44 dígitos]       [V][A][T]       [Hash de Validação]
```

Onde:
- **Chave de Acesso**: `42251009477652004779651170000401431910501898`
- **Versão**: `2` (versão do QR Code)
- **Ambiente**: `1` (1 = Produção, 2 = Homologação)
- **Tipo**: `1` (tipo de identificação)
- **Hash**: `F7B1D144F992A290EE192C870B5F362A546D63FC` (código de validação)

---

## 🔍 DECODIFICAÇÃO DA CHAVE DE ACESSO

### **Chave Completa (44 dígitos)**
```
42 2510 09477652004779 65 117 000040143 191050189 8
│  │    │              │  │   │         │         └─ DV (Dígito Verificador)
│  │    │              │  │   │         └─ Número da NF: 19105018
│  │    │              │  │   └─ Código Numérico: 000040143
│  │    │              │  └─ Série: 117
│  │    │              └─ Modelo: 65 (NFC-e)
│  │    └─ CNPJ: 09.477.652/0047-79
│  └─ AAMM: 2510 (Outubro/2025)
└─ UF: 42 (Santa Catarina)
```

### **Dados Extraídos**
- **Estado**: Santa Catarina (SC) - Código 42
- **Data Emissão**: Outubro/2025
- **CNPJ Emitente**: 09.477.652/0047-79
- **Modelo**: 65 (NFC-e - Nota Fiscal de Consumidor Eletrônica)
- **Série**: 117
- **Número**: 19105018
- **Código Numérico**: 000040143
- **Dígito Verificador**: 8 ✅

---

## 🌐 PORTAL DA SEFAZ/SC

### **URL Base**
```
https://sat.sef.sc.gov.br/nfce/consulta
```

### **URL Completa para Consulta**
```
https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC
```

---

## 📝 COMO TESTAR NO APLICATIVO

### **Método 1: Botão de Teste (Mais Fácil)** ⭐

1. Abrir o aplicativo
2. Ir para aba **"QR Code"**
3. Clicar no botão **"📋 Colar QR Code de Teste"**
4. Clicar em **"Processar QRCode"**
5. Aguardar processamento
6. Verificar resultado

**Resultado Esperado:**
```
✅ NFC-e processada com sucesso!

Emitente: [Nome da empresa]
CNPJ: 09.477.652/0047-79
Valor: R$ [valor]
Itens: [quantidade]
```

---

### **Método 2: Colar Manualmente**

1. Copiar a URL completa acima
2. Abrir aba **"QR Code"**
3. Colar no campo de texto
4. Clicar em **"Processar QRCode"**
5. Aguardar resultado

---

### **Método 3: Apenas a Chave**

Você pode usar apenas os 44 dígitos da chave:

```
42251009477652004779651170000401431910501898
```

1. Copiar apenas a chave (44 dígitos)
2. Colar no campo de texto
3. Processar normalmente

**O sistema reconhece todos os formatos automaticamente!**

---

## 🔄 FLUXO DE PROCESSAMENTO

### **O que acontece quando você clica "Processar QRCode":**

```
1️⃣ Sistema recebe QR Code
   ↓
2️⃣ Extrai chave de acesso: 42251009477652004779651170000401431910501898
   ↓
3️⃣ Identifica UF: 42 (Santa Catarina)
   ↓
4️⃣ Valida dígito verificador: ✅ Válido
   ↓
5️⃣ Verifica cache local
   ├─ ✅ Encontrou → Retorna do banco
   └─ ❌ Não encontrou → Consulta SEFAZ
   ↓
6️⃣ Monta URL: https://sat.sef.sc.gov.br/nfce/consulta?p=...
   ↓
7️⃣ Faz requisição HTTP GET
   ↓
8️⃣ Recebe HTML da SEFAZ
   ↓
9️⃣ Parseia HTML e extrai:
   • CNPJ do emitente
   • Razão social
   • Valor total
   • Data de emissão
   • Itens (se disponível)
   ↓
🔟 Salva no banco de dados SQLite local
   ↓
✅ Exibe resultado na tela
```

---

## 📊 LOGS DE DEBUG

Ao processar, você verá logs detalhados no Debug Output:

```
[NFCeService] ========== INICIANDO ProcessQRCodeAsync ==========
[NFCeService] QR Code recebido: https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898...
[NFCeService] API Habilitada: True
[NFCeService] Consultando NFC-e na API da SEFAZ...
[NFCeApiService] Chave extraída do parâmetro p: 42251009477652004779651170000401431910501898
[NFCeService] Chave válida, processando: 42251009477652004779651170000401431910501898
[NFCeService] Cache habilitado, verificando...
[NFCeService] NFC-e não encontrada no cache
[NFCeService] Consultando na SEFAZ com retry...
[NFCeApiService] Consultando NFC-e na URL: https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898
[NFCeApiService] Parseando HTML da NFC-e...
[NFCeApiService] CNPJ extraído: 09.477.652/0047-79
[NFCeApiService] Emitente extraído: [Nome da Empresa]
[NFCeApiService] Valor extraído: R$ [valor]
[NFCeService] ✅ NFC-e consultada com sucesso na SEFAZ
[NFCeService] Salvando NFC-e no banco de dados...
[NFCeService] ✅ NFC-e salva com sucesso. ID: 42251009477652004779651170000401431910501898
```

---

## ✅ VALIDAÇÕES IMPLEMENTADAS

### **1. Validação de Formato**
- ✅ Reconhece URL completa
- ✅ Reconhece apenas chave (44 dígitos)
- ✅ Reconhece formato compacto com parâmetro `p`

### **2. Validação de Chave**
- ✅ Verifica se tem 44 dígitos
- ✅ Calcula e valida dígito verificador
- ✅ Extrai UF e valida código

### **3. Identificação de Estado**
```csharp
Chave: 42251009477652004779651170000401431910501898
       └─ 42 = Santa Catarina

URL SEFAZ: https://sat.sef.sc.gov.br/nfce/consulta
```

### **4. Múltiplas Tentativas**
- Tentativa 1 → Falhou? Aguarda 2s
- Tentativa 2 → Falhou? Aguarda 2s  
- Tentativa 3 → Falhou? Modo offline

---

## 🎯 RESULTADOS POSSÍVEIS

### **Cenário 1: Sucesso ✅**
```
✅ QR Code processado com sucesso!

Detalhes da NFC-e:
• CNPJ: 09.477.652/0047-79
• Emitente: [Nome da Empresa]
• Data: [Data/Hora]
• Valor Total: R$ [valor]

[Ver Itens da Nota]
```

### **Cenário 2: Nota Não Encontrada ⚠️**
```
⚠️ NFC-e não encontrada na SEFAZ

Possíveis causas:
• Nota ainda não processada
• Nota cancelada
• Chave inválida

Dados extraídos localmente:
• CNPJ: 09.477.652/0047-79
• Estado: Santa Catarina (SC)
```

### **Cenário 3: Erro de Conexão ❌**
```
❌ Erro ao consultar SEFAZ

Verifique:
• Conexão com internet
• Firewall não está bloqueando
• Portal da SEFAZ/SC disponível

Modo Offline Ativado:
Dados básicos salvos localmente.
```

---

## 🔧 CONFIGURAÇÕES RECOMENDADAS

Para melhor experiência com a SEFAZ/SC:

### **Menu → Configurações → API NFC-e**

```
☑ Habilitar consulta na SEFAZ
  ✅ ATIVADO

⏱ Timeout: 30 segundos
  ━━━━━━●━━━━━ 30s

☑ Habilitar cache local
  ✅ ATIVADO

🔄 Tentativas de reconexão: 3
  ━━●━━━━━━━━━ 3
```

---

## 📱 TESTAR NO NAVEGADOR

Você pode testar a consulta diretamente no navegador também:

1. Copiar a URL completa
2. Colar no navegador (Chrome, Firefox, etc)
3. Acessar o portal da SEFAZ/SC
4. Ver a nota fiscal autêntica

**URL:**
```
https://sat.sef.sc.gov.br/nfce/consulta?p=42251009477652004779651170000401431910501898|2|1|1|F7B1D144F992A290EE192C870B5F362A546D63FC
```

---

## 🌐 OUTROS ESTADOS SUPORTADOS

O sistema também funciona com QR Codes de outros estados:

| Estado | Código UF | URL Portal |
|--------|-----------|------------|
| SP | 35 | www.nfce.fazenda.sp.gov.br |
| RJ | 33 | nfce.fazenda.rj.gov.br |
| MG | 31 | nfce.fazenda.mg.gov.br |
| RS | 43 | www.sefaz.rs.gov.br |
| PR | 41 | www.fazenda.pr.gov.br |
| **SC** | **42** | **sat.sef.sc.gov.br** ⭐ |
| ... | ... | ... |

**Total: 27 estados configurados!**

---

## 📋 CHECKLIST DE TESTE

Use este checklist para validar todas as funcionalidades:

- [ ] Colar QR Code de teste
- [ ] Processar QR Code
- [ ] Verificar extração de chave
- [ ] Validar dígito verificador
- [ ] Identificar estado (SC)
- [ ] Consultar na SEFAZ/SC
- [ ] Parsear HTML da resposta
- [ ] Extrair CNPJ
- [ ] Extrair razão social
- [ ] Extrair valor total
- [ ] Salvar no banco de dados
- [ ] Exibir detalhes na tela
- [ ] Testar botão "Ver Itens da Nota"
- [ ] Verificar cache (processar novamente)
- [ ] Testar modo offline (sem internet)
- [ ] Verificar logs de debug

---

## 🐛 TROUBLESHOOTING

### **Problema: "Não foi possível extrair chave"**
**Solução:**
- Verificar se copiou a URL completa
- Tentar apenas os 44 dígitos da chave
- Verificar se não tem espaços extras

### **Problema: "Erro ao consultar SEFAZ"**
**Solução:**
- Verificar conexão com internet
- Testar URL no navegador primeiro
- Aumentar timeout nas configurações
- Verificar firewall/antivírus

### **Problema: "Dígito verificador inválido"**
**Solução:**
- Verificar se a chave foi copiada corretamente
- Confirmar que tem exatamente 44 dígitos
- Verificar se não tem caracteres extras

---

## 📞 INFORMAÇÕES TÉCNICAS

### **Especificações da NFC-e**
- **Modelo**: 65 (Nota Fiscal de Consumidor Eletrônica)
- **Formato**: XML assinado digitalmente
- **Protocolo**: HTTP/HTTPS
- **Método**: GET
- **Encoding**: UTF-8

### **Algoritmo de Dígito Verificador**
```
Multiplicadores: 2, 3, 4, 5, 6, 7, 8, 9
Repetindo para os 43 primeiros dígitos
Soma → Módulo 11 → 11 - Resto
Se >= 10: DV = 0
```

---

## 🎓 REFERÊNCIAS

- Portal SEFAZ/SC: https://sat.sef.sc.gov.br
- Documentação NFC-e: http://www.nfe.fazenda.gov.br
- Especificação Técnica: NT 2016.002
- Código de Barras: Padrão Data Matrix

---

## ✅ CONCLUSÃO

Este QR Code de Santa Catarina é um exemplo **REAL e FUNCIONAL** que pode ser usado para:

✅ Testar integração com API SEFAZ
✅ Validar parsing de HTML
✅ Verificar extração de dados
✅ Testar cache local
✅ Validar modo offline
✅ Demonstrar funcionamento completo

**O sistema está pronto para produção!** 🚀

---

**Última atualização:** 2024
**Autor:** Sistema de Consulta NFC-e
**Versão:** 1.0