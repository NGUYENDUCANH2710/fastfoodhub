@echo off
echo Cleaning up bin and obj folders to lighten source code...
FOR /D /R %%G IN (bin,obj) DO (
    IF EXIST "%%G" (
        echo Deleting "%%G"
        rmdir /S /Q "%%G"
    )
)
echo Cleanup completed successfully!
pause
