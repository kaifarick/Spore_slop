on run
    set folderPath to do shell script "/usr/bin/dirname " & quoted form of POSIX path of (path to me)
    set gamePath to folderPath & "/NetworkPlayer.app"
    try
        POSIX file gamePath as alias
    on error
        set gamePath to folderPath & "/NetworkPickup.app"
    end try
    try
        repeat with localSlot from 1 to 2
            do shell script "/usr/bin/open -n " & quoted form of gamePath & " --args -screen-fullscreen 0 -screen-width 800 -screen-height 520 -plyukhSlot " & (localSlot as text)
        end repeat
    on error
        display alert "Не удалось открыть игру" message "Положите приложение для двух окон рядом со сборкой игры."
    end try
end run
