# 《象形之森》桌面浏览器试玩

与 Windows 和 PICO 共用同一份 Unity 工程。网页使用键鼠和桌面故事场景，保留故事、沙盒和 F8 切换语言。PICO 的透视和场景放置只在头显版本使用。

## 本机试玩

已有网页构建时，在 Windows 双击 `Tools/Play-Web.bat`（需要 Python 3），保持服务窗口开启。浏览器访问 http://127.0.0.1:8765/ 。关闭该窗口即可停止服务。请通过 HTTP 加载，直接双击 index.html 会受浏览器安全限制。

点击游戏画面后操作并启用浏览器声音。右下角可全屏。浏览器可能优先用 Esc 退出全屏。存档只在本机当前浏览器和站点路径下使用。清除站点数据、换域名或使用隐私窗口可能无法找回进度。关页前请等保存完成。

## 重新构建

1. 在 Unity Hub 为 6000.3.27f1 安装 Web Build Support。
2. 在 Build Profiles 切到 Web，保持项目默认故事场景列表，Title 排第一。
3. 使用 Dongba Prototype 菜单中的 Build Forest of Glyphs (Web)。命令行等价入口为 `-batchmode -quit -projectPath <工程目录> -buildTarget WebGL -executeMethod DongbaPrototype.ForestWebBuilder.Build`。
4. 默认输出到 `Builds/Web`。用环境变量 DONGBA_BUILD_ROOT 可指定暂存父目录。开发完成可切回 Windows，PC 和 Android 的构建入口不变。

## 分享

将 Web 输出目录的**内容**放入静态网站，保持文件名和目录层级。入口 index.html 应在站点或压缩包根目录。无需上传 Unity 工程、构建日志或本地测试存档。本机预览地址仅供本机使用。

资源使用 gzip 和浏览器解压兼容选项。普通静态服务器可以直接提供 .unityweb 文件。若配置原生解压，需按实际文件设置 Content-Encoding gzip 和相应 MIME（尤其是 application/wasm），避免二次压缩。使用 HTTPS 并让入口页检查更新。覆盖旧版本前先在测试地址检查首次加载、刷新续玩、声音与全屏输入。
