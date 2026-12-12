# StyleCop Analyzers for the .NET Compiler Platform

<img src="artwork/stylecop-analyzers.svg" alt="StyleCop.Analyzers icon" width="128" align="right">

[![NuGet stable](https://img.shields.io/nuget/v/StyleCop.Analyzers.svg?label=NuGet%20stable)](https://www.nuget.org/packages/StyleCop.Analyzers#versions-body-tab) [![NuGet latest, including prereleases](https://img.shields.io/nuget/vpre/StyleCop.Analyzers.svg?label=NuGet%20latest)](https://www.nuget.org/packages/StyleCop.Analyzers/absoluteLatest#versions-body-tab)
[![Build status](https://github.com/DotNetAnalyzers/StyleCopAnalyzers/actions/workflows/build.yml/badge.svg?branch=master)](https://github.com/DotNetAnalyzers/StyleCopAnalyzers/actions/workflows/build.yml) [![codecov.io](https://codecov.io/github/DotNetAnalyzers/StyleCopAnalyzers/coverage.svg?branch=master)](https://app.codecov.io/github/DotNetAnalyzers/StyleCopAnalyzers?branch=master)
[![Join the chat at https://gitter.im/DotNetAnalyzers/StyleCopAnalyzers](https://badges.gitter.im/join_chat.svg)](https://gitter.im/DotNetAnalyzers/StyleCopAnalyzers?utm_source=badge&utm_medium=badge&utm_campaign=pr-badge&utm_content=badge)

This repository contains an implementation of the StyleCop rules using the .NET Compiler Platform. Where possible, code fixes are also provided to simplify the process of correcting violations.

## Installation

See our [getting started guide](https://dotnetanalyzers.github.io/StyleCopAnalyzers/).

## Using StyleCop.Analyzers

The severity of individual rules may be customized in the standard way for Roslyn analyzers.
Many [configuration options](https://dotnetanalyzers.github.io/StyleCopAnalyzers/Configuration.html) allow you to further tailor StyleCop.Analyzers to your team's tastes.

### C# language versions

Use the [latest stable release](https://www.nuget.org/packages/StyleCop.Analyzers#versions-body-tab) for new installs. StyleCop.Analyzers `1.3.180` added C# 15 support and was tested with preview compiler packages. Testing with the stable C# 15 compiler began in `1.4.26-beta`.

The [newest package on NuGet](https://www.nuget.org/packages/StyleCop.Analyzers/absoluteLatest#versions-body-tab) may be a stable release or a prerelease. Prereleases may add diagnostics or change how they’re reported between builds.

## Contributing

See our [contribution guide](CONTRIBUTING.md).
