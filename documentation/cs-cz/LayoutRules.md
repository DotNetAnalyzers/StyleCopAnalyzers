### Pravidla rozložení (SA1500-)
Závažnost celé kategorie nastavíte v souboru **.editorconfig** takto:

```ini
dotnet_analyzer_diagnostic.category-StyleCop.CSharp.LayoutRules.severity = none
```

Pravidla, která vynucují rozložení kódu a mezery mezi řádky.

Identifikátor | Název | Popis
-----------|------|------------
[SA1500](SA1500.md) | BracesForMultiLineStatementsMustNotShareLine | Otevírací nebo uzavírací složená závorka ve výrazu, prvku nebo příkazu jazyka C# není umístěna na vlastním řádku.
[SA1501](SA1501.md) | StatementMustNotBeOnSingleLine | Příkaz jazyka C# obsahující otevírací a uzavírací závorky je zapsán úplně na jednom řádku.
[SA1502](SA1502.md) | ElementMustNotBeOnSingleLine | Prvek jazyka C# obsahující otevírací a uzavírací závorky je zapsán úplně na jednom řádku.
[SA1503](SA1503.md) | BracesMustNotBeOmitted | Otevírací a uzavírací složené závorky pro příkaz jazyka C# byly vynechány.
[SA1504](SA1504.md) | AllAccessorsMustBeSingleLineOrMultiLine | V vlastnosti, indexeru nebo události jazyka C#, je alespoň jeden z vnořených přístupových objektů zapsán na jednom řádku a alespoň jeden je zapsán přes více řádků.
[SA1505](SA1505.md) | OpeningBracesMustNotBeFollowedByBlankLine | Otevírací složená závorka v prvku, příkazu nebo výrazu jazyka C# následuje prázdný řádek.
[SA1506](SA1506.md) | ElementDocumentationHeadersMustNotBeFollowedByBlankLine | Hlavička dokumentace prvku nad prvkem jazyka C# následuje prázdný řádek.
[SA1507](SA1507.md) | CodeMustNotContainMultipleBlankLinesInARow | Kód jazyka C# obsahuje více prázdných řádků po sobě.
[SA1508](SA1508.md) | ClosingBracesMustNotBePrecededByBlankLine | Uzavírací složená závorka v prvku, příkazu nebo výrazu jazyka C# je předcházena prázdným řádkem.
[SA1509](SA1509.md) | OpeningBracesMustNotBePrecededByBlankLine | Otevírací složená závorka v prvku, příkazu nebo výrazu jazyka C# je předcházena prázdným řádkem.
[SA1510](SA1510.md) | ChainedStatementBlocksMustNotBePrecededByBlankLine | Řetězené příkazy jazyka C# jsou odděleny prázdným řádkem.
[SA1511](SA1511.md) | WhileDoFooterMustNotBePrecededByBlankLine | Zápatí `while` ve spodní části `do-while` příkazu je odděleno od příkazu prázdným řádkem.
[SA1512](SA1512.md) | SingleLineCommentsMustNotBeFollowedByBlankLine | Jednořádkový komentář v kódu C# je následován prázdným řádkem.
[SA1513](SA1513.md) | ClosingBraceMustBeFollowedByBlankLine | Uzavírací složená závorka v prvku, příkazu nebo výrazu jazyka C# není následována prázdným řádkem.
[SA1514](SA1514.md) | ElementDocumentationHeaderMustBePrecededByBlankLine | Hlavička dokumentace prvku nad prvkem jazyka C# není předcházena prázdným řádkem.
[SA1515](SA1515.md) | SingleLineCommentMustBePrecededByBlankLine | Jednořádkový komentář v kódu C# není předcházena prázdným řádkem.
[SA1516](SA1516.md) | ElementsMustBeSeparatedByBlankLine | Sousední prvky jazyka C# nejsou odděleny prázdným řádkem.
[SA1517](SA1517.md) | CodeMustNotContainBlankLinesAtStartOfFile | Soubor kódu má prázdné řádky na začátku.
[SA1518](SA1518.md) | UseLineEndingsCorrectlyAtEndOfFile | Konec řádku na konci souboru neodpovídá nastavení projektu.
[SA1519](SA1519.md) | BracesMustNotBeOmittedFromMultiLineChildStatement | Otevírací a uzavírací složené závorky pro vícenásobný příkaz jazyka C# byly vynechány.
[SA1520](SA1520.md) | UseBracesConsistently | Otevírací a uzavírací složené závorky konstrukce `if`/`else if`/`else` byly zahrnuty pro některé části, ale vynechány pro jiné.
[SA1521](SA1521.md) | AttributesMustNotBeFollowedByBlankLine | Za seznamem atributů deklarace typu nebo členu je prázdný řádek.
[SA1522](SA1522.md) | ArrowTokenMustNotBeTheLastTokenOnTheLine | Token '=>' člena s tělem výrazu, lambda výrazu nebo větve výrazu switch je posledním tokenem na řádku.
