### 布局规则 (SA1500-)
在 **.editorconfig** 文件中使用以下设置为整个类别配置严重级别：

```ini
dotnet_analyzer_diagnostic.category-StyleCop.CSharp.LayoutRules.severity = none
```

这些规则规定代码布局和行间距。

标识符 | 名称 | 说明
-----------|------|------------
[SA1500](SA1500.md) | BracesForMultiLineStatementsMustNotShareLine | C# 语句、元素或表达式中的左大括号或右大括号未独占一行。
[SA1501](SA1501.md) | StatementMustNotBeOnSingleLine | 包含左大括号和右大括号的 C# 语句全部写在同一行中。
[SA1502](SA1502.md) | ElementMustNotBeOnSingleLine | 包含左大括号和右大括号的 C# 元素全部写在同一行中。
[SA1503](SA1503.md) | BracesMustNotBeOmitted | C# 语句的左大括号和右大括号被省略。
[SA1504](SA1504.md) | AllAccessorsMustBeSingleLineOrMultiLine | C# 属性、索引器或事件中至少有一个子访问器写在单行中，且至少有一个子访问器跨越多行。
[SA1505](SA1505.md) | OpeningBracesMustNotBeFollowedByBlankLine | C# 元素、语句或表达式中的左大括号后有空行。
[SA1506](SA1506.md) | ElementDocumentationHeadersMustNotBeFollowedByBlankLine | C# 元素上方的文档注释头后有空行。
[SA1507](SA1507.md) | CodeMustNotContainMultipleBlankLinesInARow | C# 代码包含连续的多个空行。
[SA1508](SA1508.md) | ClosingBracesMustNotBePrecededByBlankLine | C# 元素、语句或表达式中的右大括号前有空行。
[SA1509](SA1509.md) | OpeningBracesMustNotBePrecededByBlankLine | C# 元素、语句或表达式中的左大括号前有空行。
[SA1510](SA1510.md) | ChainedStatementBlocksMustNotBePrecededByBlankLine | 链式 C# 语句之间有空行。
[SA1511](SA1511.md) | WhileDoFooterMustNotBePrecededByBlankLine | do-while 语句底部的 while 部分与语句之间有空行。
[SA1512](SA1512.md) | SingleLineCommentsMustNotBeFollowedByBlankLine | C# 代码中的单行注释后有空行。
[SA1513](SA1513.md) | ClosingBraceMustBeFollowedByBlankLine | C# 元素、语句或表达式中的右大括号后没有空行。
[SA1514](SA1514.md) | ElementDocumentationHeaderMustBePrecededByBlankLine | C# 元素上方的文档注释头前没有空行。
[SA1515](SA1515.md) | SingleLineCommentMustBePrecededByBlankLine | C# 代码中的单行注释前没有空行。
[SA1516](SA1516.md) | ElementsMustBeSeparatedByBlankLine | 相邻的 C# 元素之间没有空行。
[SA1517](SA1517.md) | CodeMustNotContainBlankLinesAtStartOfFile | 代码文件开头有空行。
[SA1518](SA1518.md) | UseLineEndingsCorrectlyAtEndOfFile | 文件末尾的行结束符与项目设置不一致。
[SA1519](SA1519.md) | BracesMustNotBeOmittedFromMultiLineChildStatement | 多行 C# 语句的左大括号和右大括号被省略。
[SA1520](SA1520.md) | UseBracesConsistently | 链式 `if`/`else if`/`else` 结构的某些子句包含左大括号和右大括号，其他子句却省略了它们。
[SA1521](SA1521.md) | AttributesMustNotBeFollowedByBlankLine | 类型或成员声明的特性列表后有空行。
[SA1522](SA1522.md) | ArrowTokenMustNotBeTheLastTokenOnTheLine | 表达式主体成员、lambda 或 switch 分支的“=>”标记是其所在行的最后一个标记。
