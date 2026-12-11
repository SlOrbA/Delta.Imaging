Delta.Wsq
=========

This is a WSQ encoder/decoder based on the [NIST implementation](http://www.nist.gov/itl/iad/ig/nbis.cfm). 
The underlying implementation was rebuilt from source code using GCC for Windows (32 and 64 bits), thus providing 
x86/x64 versions (as well as debug/release ones) of the codec.

As well as the codec assembly (Delta.Wsq.dll) a plugin for [Paint.NET](http://www.getpaint.net/) is also provided as a working example.

**NOTES:** 

* The managed projects target .NET 8 (`net8.0-windows`); the native `nbis` project needs the Visual Studio 2022 C++ toolset. 
Open **Delta.Wsq.sln** in Visual Studio 2022 to build everything.

* The provided **build.cmd** script builds all configuration and platforms.

* Building the native DLLs (and the NBIS static libraries from the NIST source code) is described in [nbis/BUILDING.md](nbis/BUILDING.md).

-----------------------------------------------------------------------------------------
* License: [Ms-RL][msrl]
* History page: [Here][history]
* Credits page: [Here][credits]

  [msrl]: License.md "MS-RL License"
  [history]: History.md "History"
  [credits]: Credits.md "Credits"