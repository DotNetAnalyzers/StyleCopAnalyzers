### Правила оформления (SA1500-)
Задайте уровень серьёзности для всей категории в файле **.editorconfig**:

```ini
dotnet_analyzer_diagnostic.category-StyleCop.CSharp.LayoutRules.severity = none
```

Правила, определяющие оформление кода и использование пустых строк.

Идентификатор | Имя | Описание
-----------|------|------------
[SA1500](SA1500.md) | BracesForMultiLineStatementsMustNotShareLine | Открывающая или закрывающая фигурная скобка в инструкции, элементе или выражении C# не размещена на отдельной строке.
[SA1501](SA1501.md) | StatementMustNotBeOnSingleLine | Инструкция C#, содержащая открывающую и закрывающую фигурные скобки, целиком записана на одной строке.
[SA1502](SA1502.md) | ElementMustNotBeOnSingleLine | Элемент C#, содержащий открывающую и закрывающую фигурные скобки, целиком записан на одной строке.
[SA1503](SA1503.md) | BracesMustNotBeOmitted | В инструкции C# отсутствуют открывающая и закрывающая фигурные скобки.
[SA1504](SA1504.md) | AllAccessorsMustBeSingleLineOrMultiLine | В свойстве, индексаторе или событии C# как минимум один метод доступа записан на одной строке и как минимум один — на нескольких строках.
[SA1505](SA1505.md) | OpeningBracesMustNotBeFollowedByBlankLine | После открывающей фигурной скобки в элементе, инструкции или выражении C# находится пустая строка.
[SA1506](SA1506.md) | ElementDocumentationHeadersMustNotBeFollowedByBlankLine | После блока документации, расположенного над элементом C#, находится пустая строка.
[SA1507](SA1507.md) | CodeMustNotContainMultipleBlankLinesInARow | Код C# содержит несколько пустых строк подряд.
[SA1508](SA1508.md) | ClosingBracesMustNotBePrecededByBlankLine | Перед закрывающей фигурной скобкой в элементе, инструкции или выражении C# находится пустая строка.
[SA1509](SA1509.md) | OpeningBracesMustNotBePrecededByBlankLine | Перед открывающей фигурной скобкой в элементе, инструкции или выражении C# находится пустая строка.
[SA1510](SA1510.md) | ChainedStatementBlocksMustNotBePrecededByBlankLine | Связанные инструкции C# разделены пустой строкой.
[SA1511](SA1511.md) | WhileDoFooterMustNotBePrecededByBlankLine | Завершающая часть while в инструкции do-while отделена от основной части пустой строкой.
[SA1512](SA1512.md) | SingleLineCommentsMustNotBeFollowedByBlankLine | После однострочного комментария в коде C# находится пустая строка.
[SA1513](SA1513.md) | ClosingBraceMustBeFollowedByBlankLine | После закрывающей фигурной скобки в элементе, инструкции или выражении C# отсутствует пустая строка.
[SA1514](SA1514.md) | ElementDocumentationHeaderMustBePrecededByBlankLine | Перед блоком документации, расположенным над элементом C#, отсутствует пустая строка.
[SA1515](SA1515.md) | SingleLineCommentMustBePrecededByBlankLine | Перед однострочным комментарием в коде C# отсутствует пустая строка.
[SA1516](SA1516.md) | ElementsMustBeSeparatedByBlankLine | Соседние элементы C# не разделены пустой строкой.
[SA1517](SA1517.md) | CodeMustNotContainBlankLinesAtStartOfFile | В начале файла кода находятся пустые строки.
[SA1518](SA1518.md) | UseLineEndingsCorrectlyAtEndOfFile | Переводы строк в конце файла не соответствуют настройкам проекта.
[SA1519](SA1519.md) | BracesMustNotBeOmittedFromMultiLineChildStatement | В многострочной инструкции C# отсутствуют открывающая и закрывающая фигурные скобки.
[SA1520](SA1520.md) | UseBracesConsistently | В цепочке `if`/`else if`/`else` для некоторых ветвей указаны открывающая и закрывающая фигурные скобки, а для других они опущены.
[SA1521](SA1521.md) | AttributesMustNotBeFollowedByBlankLine | После списка атрибутов в объявлении типа или члена есть пустая строка.
[SA1522](SA1522.md) | ArrowTokenMustNotBeTheLastTokenOnTheLine | Токен '=>' члена с телом-выражением, лямбда-выражения или ветви выражения switch является последним токеном в строке.
