# GamePad.App

## 初始化配置

运行一次程序，在 `%LocalApplicationData%Jgrass/GamaPad`  文件夹中，找到 `gamepad.toml` 配置文件。

```toml
GameFolders = ["D:\\gamegamegame\\game", "D:\\gamegamegame\\Mini Game\\魂斗罗"]

[[Simulators]]
SimulatorName = "Mesen"
SimulatorType = "Mesen"
FilePath = "D:\\gamegamegame\\模拟器\\Mesen_2.1.0_Windows\\Mesen.exe"
StateCacheFolder = "C:\\Users\\jgrass\\Documents\\Mesen2\\RecentGames"

[[Games]]
Id = "demo"
Name = "Demo Game"
Description = "This is a demo game for testing purposes."
MainImagePath = "path/to/demo.jpg(相对路径相对于FilePath)"
Labels = ["Demo", "Test"]
FilePath = "path/to/demo.nes"
Simulator = "None"

[[Games]]
Id = "mesen_exit"
Name = "mesen_exit"
Description = "This is a demo game for exit."
MainImagePath = ""
Labels = ["Exit", "Test"]
FilePath = 'D:\gamegamegame\game\exit_use.nes'
Simulator = "Mesen"
StateCacheFilePath = ""
```

`GameFolders` 游戏所在文件夹的数组，通常是 NES 模拟器文件

`[[Simulators]]` 模拟器，可以配置多个，目前仅支持 Mesen

FilePath 模拟器执行文件路径
StateCacheFolder 模拟器自身的状态缓存目录（这个不是随便配置的，根据模拟器的实际 SaveStates 来填写。 目前仅支持 Mesen）

`[[Games]]` 具体的游戏，对于 mesen 模拟器，必须配置一个 `mesen_exit` 游戏，用于触发游戏退出时的进度自动保存。

## 发布

直接在 Release 编译，就会在输出目录的 AppPackages 文件夹中生成安装包。

具体发布配置，见 csproj 中的 `Publish Properties` 配置部分。

重点是如下两个文件：

GamePad.App_x_x64.cer   证书文件
GamePad.App_x_x64.msix  安装包
