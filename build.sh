#!/bin/zsh
# ./build.sh          build
# ./build.sh test     run the tests
# ./build.sh pictures redraw the app icon and pictures of every panel state
# ./build.sh install  build and copy to ~/Applications
set -euo pipefail
cd "${0:A:h}"
mkdir -p build

# Command Line Tools can ship an SDK newer than their own compiler, which then can't
# build. The macOS 26 SDK matches Swift 6.2 and 6.3, so prefer it when it's there.
sdks=(/Library/Developer/CommandLineTools/SDKs/MacOSX26*.sdk(Nn))
if (( $#sdks )); then export SDKROOT=$sdks[-1]; fi
flags=(-swift-version 6 -target "$(uname -m)-apple-macosx14.0")
# Other Swift versions may warn about other things, which must not stop anyone from installing.
if [[ "${1:-}" != install ]]; then flags+=(-warnings-as-errors); fi

if [[ "${1:-}" == test ]]; then
    swiftc $flags Sources/Core.swift Sources/Mac.swift Sources/RemoteControl.swift Sources/PanelState.swift Tests/main.swift -o build/tests
    sh Tests/guard_test.sh & guard_tests=$!
    result=0
    build/tests || result=1
    wait $guard_tests || result=1
    exit $result
fi

if [[ "${1:-}" == pictures ]]; then
    swiftc $flags Sources/{Core,Mac,RemoteControl,PanelState,LaptopView,WaitingDots,PanelView,SettingsView,MenuBarGlyph}.swift Tools/*.swift -o build/pictures
    build/pictures build
    iconutil -c icns build/AppIcon.iconset -o Resources/AppIcon.icns
    exit
fi

app="build/Pocket Claude.app"
rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources"
swiftc $flags -O -parse-as-library Sources/*.swift -o "$app/Contents/MacOS/PocketClaude"
cp Resources/Info.plist "$app/Contents/"
cp Resources/guard.sh Resources/AppIcon.icns "$app/Contents/Resources/"
codesign --force --sign - "$app"

if [[ "${1:-}" == install ]]; then
    if pgrep -x PocketClaude >/dev/null; then echo "Quit Pocket Claude first."; exit 1; fi
    mkdir -p ~/Applications
    rm -rf ~/"Applications/Pocket Claude.app"
    ditto "$app" ~/"Applications/Pocket Claude.app"
    echo "Installed in ~/Applications"
fi
