Copy the following files to the FileTypes sub-folder of your
Paint.NET installation (usually C:\Program Files\Paint.NET\FileTypes):

  PdnWsq.dll     the Paint.NET file type plugin
  Delta.Wsq.dll  the managed WSQ codec
  nbis32.dll     the native NBIS codec (32-bit)
  nbis64.dll     the native NBIS codec (64-bit)

PdnWsq.dll and Delta.Wsq.dll are in the build output of the PdnWsq project.
The nbis DLLs are not copied there: take them from Delta.Wsq\dependencies or
from the GitHub release.
