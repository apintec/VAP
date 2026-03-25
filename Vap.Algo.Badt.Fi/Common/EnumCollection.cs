using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;

namespace Vap.Algo.Badt.Fi.Common
{
    public enum UnitEnum
    {
        Pixel,
        mm,
        Um,
        Um2,
    }


    public enum ErrorLevel
    {
        Error,
        Warning,
        Info
    }


    public enum AlgoModule
    {
        [Description("FPB/PCB类缺陷检测")]
        FPC_PCB_DEFECT = 1,

        [Description("POL类不良缺陷检测")]
        POL_DEFECT = 2,

        [Description("保护膜不良缺陷检测")]
        PROTECTIVE_FILM_DEFECT = 3,

        [Description("Tape不良缺陷检测")]
        TAPE_DEFECT = 4,

        [Description("易撕贴缺陷检测")]
        PULL_TAB_DEFECT = 5,

        [Description("破损（Panel）缺陷检测")]
        PANEL_DAMAGE_DEFECT = 6,

        [Description("胶类不良缺陷检测")]
        ADHESIVE_RESIDUE_DEFECT = 7,

        [Description("CG盖板类缺陷检测")]
        COVER_GLASS_DEFECT = 8,

        [Description("背光类不良缺陷检测")]
        BACKLIGHT_DEFECT = 9,
    }



    public enum DefectType
    {
        [Description("连接器-插接不良")]
        ConnectorPoorConnection,

        [Description("FPC离型膜-离型膜未撕")]
        FpcReleaseFilmNotRemoved,

        [Description("PCB-PCB漏铜")]
        PcbCopperExposure,

        [Description("PCB划伤")]
        PcbScratch,

        [Description("PCB元器件缺失")]
        PcbComponentMissing,

        [Description("POL凹痕")]
        PolDent,

        [Description("POL凸点")]
        PolBump,

        [Description("POL翘起")]
        PolLifting,

        [Description("POL错位")]
        PolMisalignment,

        [Description("保护膜异物")]
        ProtectiveFilmForeignMaterial,

        [Description("保护膜气泡")]
        ProtectiveFilmBubble,

        [Description("保护膜翘起")]
        ProtectiveFilmLifting,

        [Description("保护膜残胶")]
        ProtectiveFilmAdhesiveResidue,

        [Description("保护膜污渍")]
        ProtectiveFilmStain,

        [Description("保护膜划伤")]
        ProtectiveFilmScratch,

        [Description("Tape凸起")]
        TapeBulge,

        [Description("Tape褶皱")]
        TapeWrinkle,

        [Description("Tape open")]
        TapeOpen,

        [Description("Tape翘起")]
        TapeLifting,

        [Description("Tape磨白")]
        TapeWhitening,

        [Description("Tape破损")]
        TapeDamage,

        [Description("易撕贴偏位")]
        PullTabMisalignment,

        [Description("裂纹")]
        Crack,

        [Description("CF边崩裂")]
        CfEdgeChipping,

        [Description("TFT边崩裂")]
        TftEdgeChipping,

        [Description("角Chipping")]
        CornerChipping,

        [Description("毛刺")]
        Burr,

        [Description("PCB正胶/背胶")]
        PcbFrontAndBackAdhesive,

        [Description("PCB溢胶")]
        PcbAdhesiveOverflow,

        [Description("UV胶")]
        UvAdhesive,

        [Description("Tuffy胶")]
        TuffyAdhesive,

        [Description("Tuffy与IC下边缘视觉缺胶")]
        TuffyAndIcEdgeAdhesiveDeficiency,

        [Description("油印残留")]
        OilPrintResidue,

        [Description("油印外边缘锯齿状缺陷")]
        OilPrintOuterEdgeJaggedDefect,

        [Description("油印内边缘锯齿状缺陷")]
        OilPrintInnerEdgeJaggedDefect,

        [Description("油印空洞和漏光")]
        OilPrintVoidAndLightLeakage,

        [Description("油印中心偏位公差")]
        OilPrintCenterMisalignmentTolerance,

        [Description("边Chip")]
        EdgeChip,

        [Description("角Chip")]
        CornerChip,

        [Description("凸起")]
        Bulge,

        [Description("FPC压/折痕")]
        FpcCrease,

        [Description("背板变形")]
        BackplateDeformation,

        [Description("铁框变形")]
        MetalFrameDeformation,

        [Description("背板划伤")]
        BackplateScratch,

        [Description("B/L异物")]
        BlForeignMaterial,

        [Description("B/L柱脚不良")]
        BlStandFailure,

        [Description("B/L污渍")]
        BlStain,

        [Description("背板压痕")]
        BackplateIndentation,

        [Description("背板掉漆")]
        BackplatePaintPeeling,

        [Description("背板凹凸点")]
        BackplateUnevenSurface,

        [Description("背板异色")]
        BackplateDiscoloration
    }

}
