namespace SimpleSuperBIN.Enum
{
    public enum PageType
    {
        User,
        Home,
        Process_Program,
        Engineer,
        Digital_IO_Board,
        Log,
        Manual_Control,
        Error_Code,
        Exit,
        Total = 9
    }

    public enum SubPageType
    {
        MotionController = 30,
        Camera = 31,
        OCR = 32,
        Laser = 33,
        Canvas = 34,
        Total = 35
    }
}
