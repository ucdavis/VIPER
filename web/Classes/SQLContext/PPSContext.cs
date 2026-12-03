using Microsoft.EntityFrameworkCore;
using Viper.Models.PPS;

namespace Viper.Classes.SQLContext;

public partial class PPSContext : DbContext
{
    public PPSContext()

    {
    }

    public PPSContext(DbContextOptions<PPSContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AuditOverride> AuditOverrides { get; set; }

    public virtual DbSet<Ctlcad> Ctlcads { get; set; }

    public virtual DbSet<Ctltci> Ctltcis { get; set; }

    public virtual DbSet<Ctvhme> Ctvhmes { get; set; }

    public virtual DbSet<Dvtloa> Dvtloas { get; set; }

    public virtual DbSet<Edbeffrpt> Edbeffrpts { get; set; }

    public virtual DbSet<EdbeffrptLog> EdbeffrptLogs { get; set; }

    public virtual DbSet<EdbperV> EdbperVs { get; set; }

    public virtual DbSet<EdbperVc> EdbperVcs { get; set; }

    public virtual DbSet<EthnicityGender> EthnicityGenders { get; set; }

    public virtual DbSet<Export> Exports { get; set; }

    public virtual DbSet<FurloughTarget> FurloughTargets { get; set; }

    public virtual DbSet<GoAnywhereLog> GoAnywhereLogs { get; set; }

    public virtual DbSet<HistServiceCredit> HistServiceCredits { get; set; }

    public virtual DbSet<HistappdisV> HistappdisVs { get; set; }

    public virtual DbSet<HistloaV> HistloaVs { get; set; }

    public virtual DbSet<JobOverride> JobOverrides { get; set; }

    public virtual DbSet<OdsEmployeeFlagsDV> OdsEmployeeFlagsDVs { get; set; }

    public virtual DbSet<Prj2EmpidToPpsid> Prj2EmpidToPpsids { get; set; }

    public virtual DbSet<PsAcctCdTblV> PsAcctCdTblVs { get; set; }

    public virtual DbSet<PsActionTblV> PsActionTblVs { get; set; }

    public virtual DbSet<PsActnReasonTblV> PsActnReasonTblVs { get; set; }

    public virtual DbSet<PsAddlPayDataV> PsAddlPayDataVs { get; set; }

    public virtual DbSet<PsAddressTypTblV> PsAddressTypTblVs { get; set; }

    public virtual DbSet<PsAddressesV> PsAddressesVs { get; set; }

    public virtual DbSet<PsCitizenStsTblV> PsCitizenStsTblVs { get; set; }

    public virtual DbSet<PsCitizenshipV> PsCitizenshipVs { get; set; }

    public virtual DbSet<PsCompRatecdTblV> PsCompRatecdTblVs { get; set; }

    public virtual DbSet<PsCompensationV> PsCompensationVs { get; set; }

    public virtual DbSet<PsCountryTblV> PsCountryTblVs { get; set; }

    public virtual DbSet<PsDeptBudgetDtV> PsDeptBudgetDtVs { get; set; }

    public virtual DbSet<PsDeptBudgetErnV> PsDeptBudgetErnVs { get; set; }

    public virtual DbSet<PsDeptTblV> PsDeptTblVs { get; set; }

    public virtual DbSet<PsDiversEthnicV> PsDiversEthnicVs { get; set; }

    public virtual DbSet<PsEarningsBalV> PsEarningsBalVs { get; set; }

    public virtual DbSet<PsEarningsTblV> PsEarningsTblVs { get; set; }

    public virtual DbSet<PsEmailAddressesV> PsEmailAddressesVs { get; set; }

    public virtual DbSet<PsEmplClassTblV> PsEmplClassTblVs { get; set; }

    public virtual DbSet<PsErnProgramTblV> PsErnProgramTblVs { get; set; }

    public virtual DbSet<PsEthnicGrpTblV> PsEthnicGrpTblVs { get; set; }

    public virtual DbSet<PsGpAbsEaStaV> PsGpAbsEaStaVs { get; set; }

    public virtual DbSet<PsGpAbsEaV> PsGpAbsEaVs { get; set; }

    public virtual DbSet<PsGpAbsEventV> PsGpAbsEventVs { get; set; }

    public virtual DbSet<PsGpAbsReasonV> PsGpAbsReasonVs { get; set; }

    public virtual DbSet<PsGpPinV> PsGpPinVs { get; set; }

    public virtual DbSet<PsGpRsltAcumV> PsGpRsltAcumVs { get; set; }

    public virtual DbSet<PsJobV> PsJobVs { get; set; }

    public virtual DbSet<PsJobcodeTblV> PsJobcodeTblVs { get; set; }

    public virtual DbSet<PsJpmCatItemsV> PsJpmCatItemsVs { get; set; }

    public virtual DbSet<PsJpmCatTypesV> PsJpmCatTypesVs { get; set; }

    public virtual DbSet<PsJpmJpItemsV> PsJpmJpItemsVs { get; set; }

    public virtual DbSet<PsJpmProfileV> PsJpmProfileVs { get; set; }

    public virtual DbSet<PsPerOrgInstV> PsPerOrgInstVs { get; set; }

    public virtual DbSet<PsPersDataEffdtV> PsPersDataEffdtVs { get; set; }

    public virtual DbSet<PsPersonV> PsPersonVs { get; set; }

    public virtual DbSet<PsPersonalPhoneV> PsPersonalPhoneVs { get; set; }

    public virtual DbSet<PsPositionDataV> PsPositionDataVs { get; set; }

    public virtual DbSet<PsPrimaryJobsV> PsPrimaryJobsVs { get; set; }

    public virtual DbSet<PsUcAmSsRcdV> PsUcAmSsRcdVs { get; set; }

    public virtual DbSet<PsUcAmSsTblV> PsUcAmSsTblVs { get; set; }

    public virtual DbSet<PsUcCtoOscV> PsUcCtoOscVs { get; set; }

    public virtual DbSet<PsUcExtSystemV> PsUcExtSystemVs { get; set; }

    public virtual DbSet<PsUcFundAttribV> PsUcFundAttribVs { get; set; }

    public virtual DbSet<PsUcGpAbsEaV> PsUcGpAbsEaVs { get; set; }

    public virtual DbSet<PsUcJobCodeTblV> PsUcJobCodeTblVs { get; set; }

    public virtual DbSet<PsUcJobCodesV> PsUcJobCodesVs { get; set; }

    public virtual DbSet<PsUcJobGrpDescV> PsUcJobGrpDescVs { get; set; }

    public virtual DbSet<PsUcSsDisclosurV> PsUcSsDisclosurVs { get; set; }

    public virtual DbSet<PsUcdDmPsNamesPrefVnamesV> PsUcdDmPsNamesPrefVnamesVs { get; set; }

    public virtual DbSet<PsUnionTblV> PsUnionTblVs { get; set; }

    public virtual DbSet<PsVisaPmtDataV> PsVisaPmtDataVs { get; set; }

    public virtual DbSet<PsxlatitemV> PsxlatitemVs { get; set; }

    public virtual DbSet<ServiceCredit> ServiceCredits { get; set; }

    public virtual DbSet<ServiceCreditUnit> ServiceCreditUnits { get; set; }

    public virtual DbSet<TitlecodeGroup> TitlecodeGroups { get; set; }

    public virtual DbSet<UcdEmployeeFlagsDOverride> UcdEmployeeFlagsDOverrides { get; set; }

    public virtual DbSet<UcdFauDV> UcdFauDVs { get; set; }

    public virtual DbSet<UcdOrganizationDV> UcdOrganizationDVs { get; set; }

    public virtual DbSet<UcdaptdisV> UcdaptdisVs { get; set; }

    public virtual DbSet<UcpathItemNote> UcpathItemNotes { get; set; }

    public virtual DbSet<UcpathMissingPerson> UcpathMissingPeople { get; set; }

    public virtual DbSet<UcpathOverride> UcpathOverrides { get; set; }

    public virtual DbSet<UcpathVerificationItem> UcpathVerificationItems { get; set; }

    public virtual DbSet<UpdateLog> UpdateLogs { get; set; }

    public virtual DbSet<VwAccrual> VwAccruals { get; set; }

    public virtual DbSet<VwJobCodeAndGroup> VwJobCodeAndGroups { get; set; }

    public virtual DbSet<VwLoa> VwLoas { get; set; }

    public virtual DbSet<VwPerson> VwPeople { get; set; }

    public virtual DbSet<VwPersonAccrual> VwPersonAccruals { get; set; }

    public virtual DbSet<VwPersonJobPosition> VwPersonJobPositions { get; set; }

    public virtual DbSet<VwPersonJobPositionAll> VwPersonJobPositionAlls { get; set; }

    public virtual DbSet<VwRankStepEthnicityPayRate> VwRankStepEthnicityPayRates { get; set; }

    public virtual DbSet<VwStipend> VwStipends { get; set; }

    public virtual DbSet<VwUserinfoUser> VwUserinfoUsers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditOverride>(entity =>
        {
            entity.ToTable("auditOverride");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Action)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("action");
            entity.Property(e => e.After).HasColumnName("after");
            entity.Property(e => e.Area)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("area");
            entity.Property(e => e.Before).HasColumnName("before");
            entity.Property(e => e.ModifiedBy)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("modifiedBy");
            entity.Property(e => e.Timestamp)
                .HasColumnType("datetime")
                .HasColumnName("timestamp");
        });

        modelBuilder.Entity<Ctlcad>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("CTLCAD");

            entity.Property(e => e.CadB1PayDay)
                .HasMaxLength(1)
                .HasColumnName("CAD_B1_PAY_DAY");
            entity.Property(e => e.CadB1PayEnd)
                .HasMaxLength(1)
                .HasColumnName("CAD_B1_PAY_END");
            entity.Property(e => e.CadB2PayDay)
                .HasMaxLength(1)
                .HasColumnName("CAD_B2_PAY_DAY");
            entity.Property(e => e.CadB2PayEnd)
                .HasMaxLength(1)
                .HasColumnName("CAD_B2_PAY_END");
            entity.Property(e => e.CadDay)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("CAD_DAY");
            entity.Property(e => e.CadDayType)
                .HasMaxLength(1)
                .HasColumnName("CAD_DAY_TYPE");
            entity.Property(e => e.CadLastAction)
                .HasMaxLength(1)
                .HasColumnName("CAD_LAST_ACTION");
            entity.Property(e => e.CadLastActionDt).HasColumnName("CAD_LAST_ACTION_DT");
            entity.Property(e => e.CadMaPayDay)
                .HasMaxLength(1)
                .HasColumnName("CAD_MA_PAY_DAY");
            entity.Property(e => e.CadMaPayEnd)
                .HasMaxLength(1)
                .HasColumnName("CAD_MA_PAY_END");
            entity.Property(e => e.CadMoPayDay)
                .HasMaxLength(1)
                .HasColumnName("CAD_MO_PAY_DAY");
            entity.Property(e => e.CadMoPayEnd)
                .HasMaxLength(1)
                .HasColumnName("CAD_MO_PAY_END");
            entity.Property(e => e.CadMonth)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("CAD_MONTH");
            entity.Property(e => e.CadSmPayDay)
                .HasMaxLength(1)
                .HasColumnName("CAD_SM_PAY_DAY");
            entity.Property(e => e.CadSmPayEnd)
                .HasMaxLength(1)
                .HasColumnName("CAD_SM_PAY_END");
            entity.Property(e => e.CadYear)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("CAD_YEAR");
        });

        modelBuilder.Entity<Ctltci>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("CTLTCI");

            entity.Property(e => e.TciAllFlag)
                .HasMaxLength(1)
                .HasColumnName("TCI_ALL_FLAG");
            entity.Property(e => e.TciByAgreemFlag)
                .HasMaxLength(1)
                .HasColumnName("TCI_BY_AGREEM_FLAG");
            entity.Property(e => e.TciCiEffDt).HasColumnName("TCI_CI_EFF_DT");
            entity.Property(e => e.TciCtoOsc)
                .HasMaxLength(3)
                .HasColumnName("TCI_CTO_OSC");
            entity.Property(e => e.TciEffectiveDate).HasColumnName("TCI_EFFECTIVE_DATE");
            entity.Property(e => e.TciFlsaStatusCd)
                .HasMaxLength(1)
                .HasColumnName("TCI_FLSA_STATUS_CD");
            entity.Property(e => e.TciFoc)
                .HasMaxLength(1)
                .HasColumnName("TCI_FOC");
            entity.Property(e => e.TciFocSubcatCd)
                .HasMaxLength(2)
                .HasColumnName("TCI_FOC_SUBCAT_CD");
            entity.Property(e => e.TciFrznTitleDt).HasColumnName("TCI_FRZN_TITLE_DT");
            entity.Property(e => e.TciFrznTitleFlg)
                .HasMaxLength(1)
                .HasColumnName("TCI_FRZN_TITLE_FLG");
            entity.Property(e => e.TciHealthFlag)
                .HasMaxLength(1)
                .HasColumnName("TCI_HEALTH_FLAG");
            entity.Property(e => e.TciLastClsRvDt).HasColumnName("TCI_LAST_CLS_RV_DT");
            entity.Property(e => e.TciLinkgCdTitle)
                .HasMaxLength(3)
                .HasColumnName("TCI_LINKG_CD_TITLE");
            entity.Property(e => e.TciOvrtmExmptCd)
                .HasMaxLength(1)
                .HasColumnName("TCI_OVRTM_EXMPT_CD");
            entity.Property(e => e.TciPayscaleCode)
                .HasMaxLength(1)
                .HasColumnName("TCI_PAYSCALE_CODE");
            entity.Property(e => e.TciPersonlPgmCd)
                .HasMaxLength(1)
                .HasColumnName("TCI_PERSONL_PGM_CD");
            entity.Property(e => e.TciRelatedUnit)
                .HasMaxLength(2)
                .HasColumnName("TCI_RELATED_UNIT");
            entity.Property(e => e.TciRetireCode1)
                .HasMaxLength(1)
                .HasColumnName("TCI_RETIRE_CODE_1");
            entity.Property(e => e.TciRetireCode2)
                .HasMaxLength(1)
                .HasColumnName("TCI_RETIRE_CODE_2");
            entity.Property(e => e.TciRstricTtlFlg)
                .HasMaxLength(1)
                .HasColumnName("TCI_RSTRIC_TTL_FLG");
            entity.Property(e => e.TciSoc)
                .HasMaxLength(3)
                .HasColumnName("TCI_SOC");
            entity.Property(e => e.TciStndHrPerWk)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("TCI_STND_HR_PER_WK");
            entity.Property(e => e.TciSupervisorFlg)
                .HasMaxLength(1)
                .HasColumnName("TCI_SUPERVISOR_FLG");
            entity.Property(e => e.TciTitleAbolDt).HasColumnName("TCI_TITLE_ABOL_DT");
            entity.Property(e => e.TciTitleAbolFlg)
                .HasMaxLength(1)
                .HasColumnName("TCI_TITLE_ABOL_FLG");
            entity.Property(e => e.TciTitleCode)
                .HasMaxLength(4)
                .HasColumnName("TCI_TITLE_CODE");
            entity.Property(e => e.TciTitleName)
                .HasMaxLength(150)
                .HasColumnName("TCI_TITLE_NAME");
            entity.Property(e => e.TciTitleNmAbbrv)
                .HasMaxLength(30)
                .HasColumnName("TCI_TITLE_NM_ABBRV");
            entity.Property(e => e.TciTitleSpclHnd)
                .HasMaxLength(1)
                .HasColumnName("TCI_TITLE_SPCL_HND");
            entity.Property(e => e.TciTitleUnitCd)
                .HasMaxLength(2)
                .HasColumnName("TCI_TITLE_UNIT_CD");
            entity.Property(e => e.TciUcLocation)
                .HasMaxLength(2)
                .HasColumnName("TCI_UC_LOCATION");
            entity.Property(e => e.TciUpdtSource)
                .HasMaxLength(8)
                .HasColumnName("TCI_UPDT_SOURCE");
            entity.Property(e => e.TciUpdtTimestamp)
                .HasMaxLength(26)
                .HasColumnName("TCI_UPDT_TIMESTAMP");
            entity.Property(e => e.TciUseOfTitle)
                .HasMaxLength(1)
                .HasColumnName("TCI_USE_OF_TITLE");
        });

        modelBuilder.Entity<Ctvhme>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("CTVHME");

            entity.Property(e => e.HmeAbrvDeptName)
                .HasMaxLength(15)
                .HasColumnName("HME_ABRV_DEPT_NAME");
            entity.Property(e => e.HmeCampusData)
                .HasMaxLength(25)
                .HasColumnName("HME_CAMPUS_DATA");
            entity.Property(e => e.HmeCntlPoint)
                .HasMaxLength(6)
                .HasColumnName("HME_CNTL_POINT");
            entity.Property(e => e.HmeDeptAddress)
                .HasMaxLength(30)
                .HasColumnName("HME_DEPT_ADDRESS");
            entity.Property(e => e.HmeDeptLocCode)
                .HasMaxLength(2)
                .HasColumnName("HME_DEPT_LOC_CODE");
            entity.Property(e => e.HmeDeptMailCode)
                .HasMaxLength(5)
                .HasColumnName("HME_DEPT_MAIL_CODE");
            entity.Property(e => e.HmeDeptName)
                .HasMaxLength(30)
                .HasColumnName("HME_DEPT_NAME");
            entity.Property(e => e.HmeDeptNo)
                .HasMaxLength(6)
                .HasColumnName("HME_DEPT_NO");
            entity.Property(e => e.HmeDeptTypeCd)
                .HasMaxLength(2)
                .HasColumnName("HME_DEPT_TYPE_CD");
            entity.Property(e => e.HmeLastAction)
                .HasMaxLength(1)
                .HasColumnName("HME_LAST_ACTION");
            entity.Property(e => e.HmeLastActionDt).HasColumnName("HME_LAST_ACTION_DT");
            entity.Property(e => e.HmeLayoffUnitCd)
                .HasMaxLength(6)
                .HasColumnName("HME_LAYOFF_UNIT_CD");
            entity.Property(e => e.HmeOnlyAddress)
                .HasMaxLength(1)
                .HasColumnName("HME_ONLY_ADDRESS");
            entity.Property(e => e.HmeOrgUnitCd)
                .HasMaxLength(4)
                .HasColumnName("HME_ORG_UNIT_CD");
            entity.Property(e => e.HmePickupMail)
                .HasMaxLength(1)
                .HasColumnName("HME_PICKUP_MAIL");
            entity.Property(e => e.HmeSubLocation)
                .HasMaxLength(1)
                .HasColumnName("HME_SUB_LOCATION");
            entity.Property(e => e.PrimaryInd)
                .HasMaxLength(1)
                .HasColumnName("PRIMARY_IND");
            entity.Property(e => e.SchAbbrv)
                .HasMaxLength(12)
                .HasColumnName("SCH_ABBRV");
            entity.Property(e => e.UcdDeptName)
                .HasMaxLength(35)
                .HasColumnName("UCD_DEPT_NAME");
            entity.Property(e => e.UcdDivisionDescription)
                .HasMaxLength(25)
                .HasColumnName("UCD_DIVISION_DESCRIPTION");
            entity.Property(e => e.UcdLocationCode)
                .HasMaxLength(1)
                .HasColumnName("UCD_LOCATION_CODE");
            entity.Property(e => e.UcdLocationDescription)
                .HasMaxLength(19)
                .HasColumnName("UCD_LOCATION_DESCRIPTION");
            entity.Property(e => e.UcdSchoolDivision)
                .HasMaxLength(2)
                .HasColumnName("UCD_SCHOOL_DIVISION");
            entity.Property(e => e.UsedInd)
                .HasMaxLength(1)
                .HasColumnName("USED_IND");
        });

        modelBuilder.Entity<Dvtloa>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("DVTLOA");

            entity.Property(e => e.LoaCode)
                .HasMaxLength(2)
                .HasColumnName("LOA_CODE");
            entity.Property(e => e.LoaDescription)
                .HasMaxLength(40)
                .HasColumnName("LOA_DESCRIPTION");
        });

        modelBuilder.Entity<Edbeffrpt>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("edbeffrpt");

            entity.Property(e => e.EdbeffActual)
                .HasColumnType("numeric(13, 4)")
                .HasColumnName("edbeff_actual");
            entity.Property(e => e.EdbeffApptNum).HasColumnName("edbeff_appt_num");
            entity.Property(e => e.EdbeffDistDos)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("edbeff_dist_dos");
            entity.Property(e => e.EdbeffDistNum).HasColumnName("edbeff_dist_num");
            entity.Property(e => e.EdbeffDistPayrate)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("edbeff_dist_payrate");
            entity.Property(e => e.EdbeffDistPercent)
                .HasColumnType("numeric(5, 4)")
                .HasColumnName("edbeff_dist_percent");
            entity.Property(e => e.EdbeffDistStep)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("edbeff_dist_step");
            entity.Property(e => e.EdbeffDosAnnualRate)
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("edbeff_dos_annual_rate");
            entity.Property(e => e.EdbeffEmpName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("edbeff_emp_name");
            entity.Property(e => e.EdbeffEmployeeId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("edbeff_employee_id");
            entity.Property(e => e.EdbeffFau)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("edbeff_fau");
            entity.Property(e => e.EdbeffGrossamt)
                .HasColumnType("numeric(13, 4)")
                .HasColumnName("edbeff_grossamt");
            entity.Property(e => e.EdbeffPayBeginDate)
                .HasColumnType("datetime")
                .HasColumnName("edbeff_pay_begin_date");
            entity.Property(e => e.EdbeffPayEndDate)
                .HasColumnType("datetime")
                .HasColumnName("edbeff_pay_end_date");
            entity.Property(e => e.EdbeffSeqNum).HasColumnName("edbeff_seq_num");
            entity.Property(e => e.EdbeffTitleCode)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("edbeff_title_code");
            entity.Property(e => e.EdbeffUnitDos)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("edbeff_unit_dos");
            entity.Property(e => e.EdbeffUnitPayrate)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("edbeff_unit_payrate");
            entity.Property(e => e.EdbeffUnitPercent)
                .HasColumnType("numeric(5, 4)")
                .HasColumnName("edbeff_unit_percent");
            entity.Property(e => e.EdbeffUnitStfAnnual)
                .HasColumnType("numeric(13, 4)")
                .HasColumnName("edbeff_unit_stf_annual");
            entity.Property(e => e.EdbeffUnitStfFte)
                .HasColumnType("numeric(3, 2)")
                .HasColumnName("edbeff_unit_stf_fte");
        });

        modelBuilder.Entity<EdbeffrptLog>(entity =>
        {
            entity.HasKey(e => e.EffrptId);

            entity.ToTable("edbeffrpt_log");

            entity.Property(e => e.EffrptId).HasColumnName("effrpt_id");
            entity.Property(e => e.EffrptDldate)
                .HasColumnType("datetime")
                .HasColumnName("effrpt_dldate");
        });

        modelBuilder.Entity<EdbperV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("EDBPER_V");

            entity.Property(e => e.Aasel)
                .HasMaxLength(1)
                .HasColumnName("AASEL");
            entity.Property(e => e.Academic)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC");
            entity.Property(e => e.AcademicFederation)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC_FEDERATION");
            entity.Property(e => e.AcademicSenate)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC_SENATE");
            entity.Property(e => e.AltDeptCd)
                .HasMaxLength(6)
                .HasColumnName("ALT_DEPT_CD");
            entity.Property(e => e.AltHomeDept)
                .HasMaxLength(6)
                .HasColumnName("ALT_HOME_DEPT");
            entity.Property(e => e.BirthDate).HasColumnName("BIRTH_DATE");
            entity.Property(e => e.Confidential)
                .HasMaxLength(1)
                .HasColumnName("CONFIDENTIAL");
            entity.Property(e => e.CreditFromDate).HasColumnName("CREDIT_FROM_DATE");
            entity.Property(e => e.CutCapEligInd)
                .HasMaxLength(1)
                .HasColumnName("CUT_CAP_ELIG_IND");
            entity.Property(e => e.EduLevel)
                .HasMaxLength(1)
                .HasColumnName("EDU_LEVEL");
            entity.Property(e => e.EduLevelYr)
                .HasMaxLength(2)
                .HasColumnName("EDU_LEVEL_YR");
            entity.Property(e => e.EmpCbuc)
                .HasMaxLength(2)
                .HasColumnName("EMP_CBUC");
            entity.Property(e => e.EmpChangedAt).HasColumnName("EMP_CHANGED_AT");
            entity.Property(e => e.EmpDistUnitCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_DIST_UNIT_CODE");
            entity.Property(e => e.EmpName)
                .HasMaxLength(26)
                .HasColumnName("EMP_NAME");
            entity.Property(e => e.EmpOrgAddrRlse)
                .HasMaxLength(1)
                .HasColumnName("EMP_ORG_ADDR_RLSE");
            entity.Property(e => e.EmpOrgPhoneRlse)
                .HasMaxLength(1)
                .HasColumnName("EMP_ORG_PHONE_RLSE");
            entity.Property(e => e.EmpPriorName)
                .HasMaxLength(26)
                .HasColumnName("EMP_PRIOR_NAME");
            entity.Property(e => e.EmpRelCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_REL_CODE");
            entity.Property(e => e.EmpRelUnit)
                .HasMaxLength(2)
                .HasColumnName("EMP_REL_UNIT");
            entity.Property(e => e.EmpRepCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_REP_CODE");
            entity.Property(e => e.EmpSpecHand)
                .HasMaxLength(1)
                .HasColumnName("EMP_SPEC_HAND");
            entity.Property(e => e.EmpStatus)
                .HasMaxLength(1)
                .HasColumnName("EMP_STATUS");
            entity.Property(e => e.EmpStatusChgDt).HasColumnName("EMP_STATUS_CHG_DT");
            entity.Property(e => e.EmplmtCredit)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("EMPLMT_CREDIT");
            entity.Property(e => e.EmployeeId)
                .HasMaxLength(9)
                .HasColumnName("EMPLOYEE_ID");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.HireDate).HasColumnName("HIRE_DATE");
            entity.Property(e => e.HomeAddrRlse)
                .HasMaxLength(1)
                .HasColumnName("HOME_ADDR_RLSE");
            entity.Property(e => e.HomeDept)
                .HasMaxLength(6)
                .HasColumnName("HOME_DEPT");
            entity.Property(e => e.HomePhone)
                .HasMaxLength(10)
                .HasColumnName("HOME_PHONE");
            entity.Property(e => e.HomePhoneRlse)
                .HasMaxLength(1)
                .HasColumnName("HOME_PHONE_RLSE");
            entity.Property(e => e.JobGroupId)
                .HasMaxLength(3)
                .HasColumnName("JOB_GROUP_ID");
            entity.Property(e => e.LadderRank)
                .HasMaxLength(1)
                .HasColumnName("LADDER_RANK");
            entity.Property(e => e.LastAction)
                .HasMaxLength(2)
                .HasColumnName("LAST_ACTION");
            entity.Property(e => e.LastActionDate).HasColumnName("LAST_ACTION_DATE");
            entity.Property(e => e.LastActionOther)
                .HasMaxLength(8)
                .HasColumnName("LAST_ACTION_OTHER");
            entity.Property(e => e.LastChgDate).HasColumnName("LAST_CHG_DATE");
            entity.Property(e => e.LastDayOnPay).HasColumnName("LAST_DAY_ON_PAY");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.LoaBeginDate).HasColumnName("LOA_BEGIN_DATE");
            entity.Property(e => e.LoaReturnDate).HasColumnName("LOA_RETURN_DATE");
            entity.Property(e => e.LoaStatusInd)
                .HasMaxLength(1)
                .HasColumnName("LOA_STATUS_IND");
            entity.Property(e => e.LoaTypeCode)
                .HasMaxLength(2)
                .HasColumnName("LOA_TYPE_CODE");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(30)
                .HasColumnName("MIDDLE_NAME");
            entity.Property(e => e.Msp)
                .HasMaxLength(1)
                .HasColumnName("MSP");
            entity.Property(e => e.MspCareer)
                .HasMaxLength(1)
                .HasColumnName("MSP_CAREER");
            entity.Property(e => e.MspCareerPartialyr)
                .HasMaxLength(1)
                .HasColumnName("MSP_CAREER_PARTIALYR");
            entity.Property(e => e.MspCasual)
                .HasMaxLength(1)
                .HasColumnName("MSP_CASUAL");
            entity.Property(e => e.MspContract)
                .HasMaxLength(1)
                .HasColumnName("MSP_CONTRACT");
            entity.Property(e => e.MspSeniorMgmt)
                .HasMaxLength(1)
                .HasColumnName("MSP_SENIOR_MGMT");
            entity.Property(e => e.Namesuffix)
                .HasMaxLength(4)
                .HasColumnName("NAMESUFFIX");
            entity.Property(e => e.NetId)
                .HasMaxLength(10)
                .HasColumnName("NET_ID");
            entity.Property(e => e.NextSalaryRev)
                .HasMaxLength(1)
                .HasColumnName("NEXT_SALARY_REV");
            entity.Property(e => e.NextSalrevDate).HasColumnName("NEXT_SALREV_DATE");
            entity.Property(e => e.OathSignDate).HasColumnName("OATH_SIGN_DATE");
            entity.Property(e => e.OrigHireDate).HasColumnName("ORIG_HIRE_DATE");
            entity.Property(e => e.PafGenNum)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("PAF_GEN_NUM");
            entity.Property(e => e.PerCurrStudFlag)
                .HasMaxLength(1)
                .HasColumnName("PER_CURR_STUD_FLAG");
            entity.Property(e => e.PrimaryApptNum)
                .HasMaxLength(2)
                .HasColumnName("PRIMARY_APPT_NUM");
            entity.Property(e => e.PrimaryDistNum)
                .HasMaxLength(2)
                .HasColumnName("PRIMARY_DIST_NUM");
            entity.Property(e => e.PrimaryTitle)
                .HasMaxLength(4)
                .HasColumnName("PRIMARY_TITLE");
            entity.Property(e => e.PriorServiceCode)
                .HasMaxLength(1)
                .HasColumnName("PRIOR_SERVICE_CODE");
            entity.Property(e => e.PriorServiceMths)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("PRIOR_SERVICE_MTHS");
            entity.Property(e => e.ProbEndDate).HasColumnName("PROB_END_DATE");
            entity.Property(e => e.RegisterdUnits)
                .HasColumnType("numeric(3, 1)")
                .HasColumnName("REGISTERD_UNITS");
            entity.Property(e => e.SchoolDivision)
                .HasMaxLength(2)
                .HasColumnName("SCHOOL_DIVISION");
            entity.Property(e => e.SeparateDate).HasColumnName("SEPARATE_DATE");
            entity.Property(e => e.SeparateDestin)
                .HasMaxLength(1)
                .HasColumnName("SEPARATE_DESTIN");
            entity.Property(e => e.SeparateReason)
                .HasMaxLength(2)
                .HasColumnName("SEPARATE_REASON");
            entity.Property(e => e.SklAccrThruDate).HasColumnName("SKL_ACCR_THRU_DATE");
            entity.Property(e => e.SpouseName)
                .HasMaxLength(25)
                .HasColumnName("SPOUSE_NAME");
            entity.Property(e => e.SpouseNameRlse)
                .HasMaxLength(1)
                .HasColumnName("SPOUSE_NAME_RLSE");
            entity.Property(e => e.Ssp)
                .HasMaxLength(1)
                .HasColumnName("SSP");
            entity.Property(e => e.SspCareer)
                .HasMaxLength(1)
                .HasColumnName("SSP_CAREER");
            entity.Property(e => e.SspCareerPartialyr)
                .HasMaxLength(1)
                .HasColumnName("SSP_CAREER_PARTIALYR");
            entity.Property(e => e.SspCasual)
                .HasMaxLength(1)
                .HasColumnName("SSP_CASUAL");
            entity.Property(e => e.SspCasualRestricted)
                .HasMaxLength(1)
                .HasColumnName("SSP_CASUAL_RESTRICTED");
            entity.Property(e => e.SspContract)
                .HasMaxLength(1)
                .HasColumnName("SSP_CONTRACT");
            entity.Property(e => e.SspPerDiem)
                .HasMaxLength(1)
                .HasColumnName("SSP_PER_DIEM");
            entity.Property(e => e.StudentStatus)
                .HasMaxLength(1)
                .HasColumnName("STUDENT_STATUS");
            entity.Property(e => e.Supervisor)
                .HasMaxLength(1)
                .HasColumnName("SUPERVISOR");
            entity.Property(e => e.TeachingFaculty)
                .HasMaxLength(1)
                .HasColumnName("TEACHING_FACULTY");
            entity.Property(e => e.UcdAdcCode)
                .HasMaxLength(1)
                .HasColumnName("UCD_ADC_CODE");
            entity.Property(e => e.UcdAdcDate).HasColumnName("UCD_ADC_DATE");
            entity.Property(e => e.UcdAdminDept)
                .HasMaxLength(6)
                .HasColumnName("UCD_ADMIN_DEPT");
            entity.Property(e => e.UcdEmail)
                .HasMaxLength(60)
                .HasColumnName("UCD_EMAIL");
            entity.Property(e => e.UcdMailid)
                .HasMaxLength(32)
                .HasColumnName("UCD_MAILID");
            entity.Property(e => e.UcdPiEligible)
                .HasMaxLength(1)
                .HasColumnName("UCD_PI_ELIGIBLE");
            entity.Property(e => e.UcdPiSource)
                .HasMaxLength(1)
                .HasColumnName("UCD_PI_SOURCE");
            entity.Property(e => e.UcdWorkDept)
                .HasMaxLength(6)
                .HasColumnName("UCD_WORK_DEPT");
            entity.Property(e => e.Ucdloginid)
                .HasMaxLength(8)
                .HasColumnName("UCDLOGINID");
            entity.Property(e => e.VisaEndDate).HasColumnName("VISA_END_DATE");
            entity.Property(e => e.VisaType)
                .HasMaxLength(2)
                .HasColumnName("VISA_TYPE");
            entity.Property(e => e.WorkLoc)
                .HasMaxLength(1)
                .HasColumnName("WORK_LOC");
            entity.Property(e => e.Wosemp)
                .HasMaxLength(1)
                .HasColumnName("WOSEMP");
        });

        modelBuilder.Entity<EdbperVc>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("EDBPER_VC");

            entity.Property(e => e.Aasel)
                .HasMaxLength(1)
                .HasColumnName("AASEL");
            entity.Property(e => e.Academic)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC");
            entity.Property(e => e.AcademicFederation)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC_FEDERATION");
            entity.Property(e => e.AcademicSenate)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC_SENATE");
            entity.Property(e => e.AdminSchDiv)
                .HasMaxLength(2)
                .HasColumnName("ADMIN_SCH_DIV");
            entity.Property(e => e.AltDeptCd)
                .HasMaxLength(6)
                .HasColumnName("ALT_DEPT_CD");
            entity.Property(e => e.AltHomeDept)
                .HasMaxLength(6)
                .HasColumnName("ALT_HOME_DEPT");
            entity.Property(e => e.BirthDate).HasColumnName("BIRTH_DATE");
            entity.Property(e => e.Confidential)
                .HasMaxLength(1)
                .HasColumnName("CONFIDENTIAL");
            entity.Property(e => e.CreditFromDate).HasColumnName("CREDIT_FROM_DATE");
            entity.Property(e => e.CutCapEligInd)
                .HasMaxLength(1)
                .HasColumnName("CUT_CAP_ELIG_IND");
            entity.Property(e => e.EduLevel)
                .HasMaxLength(1)
                .HasColumnName("EDU_LEVEL");
            entity.Property(e => e.EduLevelYr)
                .HasMaxLength(2)
                .HasColumnName("EDU_LEVEL_YR");
            entity.Property(e => e.EmpCbuc)
                .HasMaxLength(2)
                .HasColumnName("EMP_CBUC");
            entity.Property(e => e.EmpChangedAt).HasColumnName("EMP_CHANGED_AT");
            entity.Property(e => e.EmpDistUnitCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_DIST_UNIT_CODE");
            entity.Property(e => e.EmpName)
                .HasMaxLength(26)
                .HasColumnName("EMP_NAME");
            entity.Property(e => e.EmpOrgAddrRlse)
                .HasMaxLength(1)
                .HasColumnName("EMP_ORG_ADDR_RLSE");
            entity.Property(e => e.EmpOrgPhoneRlse)
                .HasMaxLength(1)
                .HasColumnName("EMP_ORG_PHONE_RLSE");
            entity.Property(e => e.EmpPriorName)
                .HasMaxLength(26)
                .HasColumnName("EMP_PRIOR_NAME");
            entity.Property(e => e.EmpRelCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_REL_CODE");
            entity.Property(e => e.EmpRelUnit)
                .HasMaxLength(2)
                .HasColumnName("EMP_REL_UNIT");
            entity.Property(e => e.EmpRepCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_REP_CODE");
            entity.Property(e => e.EmpSpecHand)
                .HasMaxLength(1)
                .HasColumnName("EMP_SPEC_HAND");
            entity.Property(e => e.EmpStatus)
                .HasMaxLength(1)
                .HasColumnName("EMP_STATUS");
            entity.Property(e => e.EmpStatusChgDt).HasColumnName("EMP_STATUS_CHG_DT");
            entity.Property(e => e.EmplmtCredit)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("EMPLMT_CREDIT");
            entity.Property(e => e.EmployeeId)
                .HasMaxLength(9)
                .HasColumnName("EMPLOYEE_ID");
            entity.Property(e => e.EthnicId)
                .HasMaxLength(1)
                .HasColumnName("ETHNIC_ID");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.GradStudent)
                .HasMaxLength(1)
                .HasColumnName("GRAD_STUDENT");
            entity.Property(e => e.HandicapStat)
                .HasMaxLength(1)
                .HasColumnName("HANDICAP_STAT");
            entity.Property(e => e.HireDate).HasColumnName("HIRE_DATE");
            entity.Property(e => e.HomeAddrRlse)
                .HasMaxLength(1)
                .HasColumnName("HOME_ADDR_RLSE");
            entity.Property(e => e.HomeDept)
                .HasMaxLength(6)
                .HasColumnName("HOME_DEPT");
            entity.Property(e => e.HomePhone)
                .HasMaxLength(10)
                .HasColumnName("HOME_PHONE");
            entity.Property(e => e.HomePhoneRlse)
                .HasMaxLength(1)
                .HasColumnName("HOME_PHONE_RLSE");
            entity.Property(e => e.JobGroupId)
                .HasMaxLength(3)
                .HasColumnName("JOB_GROUP_ID");
            entity.Property(e => e.LadderRank)
                .HasMaxLength(1)
                .HasColumnName("LADDER_RANK");
            entity.Property(e => e.LastAction)
                .HasMaxLength(2)
                .HasColumnName("LAST_ACTION");
            entity.Property(e => e.LastActionDate).HasColumnName("LAST_ACTION_DATE");
            entity.Property(e => e.LastActionOther)
                .HasMaxLength(8)
                .HasColumnName("LAST_ACTION_OTHER");
            entity.Property(e => e.LastChgDate).HasColumnName("LAST_CHG_DATE");
            entity.Property(e => e.LastDayOnPay).HasColumnName("LAST_DAY_ON_PAY");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.LoaBeginDate).HasColumnName("LOA_BEGIN_DATE");
            entity.Property(e => e.LoaReturnDate).HasColumnName("LOA_RETURN_DATE");
            entity.Property(e => e.LoaStatusInd)
                .HasMaxLength(1)
                .HasColumnName("LOA_STATUS_IND");
            entity.Property(e => e.LoaTypeCode)
                .HasMaxLength(2)
                .HasColumnName("LOA_TYPE_CODE");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(30)
                .HasColumnName("MIDDLE_NAME");
            entity.Property(e => e.Msp)
                .HasMaxLength(1)
                .HasColumnName("MSP");
            entity.Property(e => e.MspCareer)
                .HasMaxLength(1)
                .HasColumnName("MSP_CAREER");
            entity.Property(e => e.MspCareerPartialyr)
                .HasMaxLength(1)
                .HasColumnName("MSP_CAREER_PARTIALYR");
            entity.Property(e => e.MspCasual)
                .HasMaxLength(1)
                .HasColumnName("MSP_CASUAL");
            entity.Property(e => e.MspContract)
                .HasMaxLength(1)
                .HasColumnName("MSP_CONTRACT");
            entity.Property(e => e.MspSeniorMgmt)
                .HasMaxLength(1)
                .HasColumnName("MSP_SENIOR_MGMT");
            entity.Property(e => e.Namesuffix)
                .HasMaxLength(4)
                .HasColumnName("NAMESUFFIX");
            entity.Property(e => e.NetId)
                .HasMaxLength(10)
                .HasColumnName("NET_ID");
            entity.Property(e => e.NextSalaryRev)
                .HasMaxLength(1)
                .HasColumnName("NEXT_SALARY_REV");
            entity.Property(e => e.NextSalrevDate).HasColumnName("NEXT_SALREV_DATE");
            entity.Property(e => e.OathSignDate).HasColumnName("OATH_SIGN_DATE");
            entity.Property(e => e.OrigHireDate).HasColumnName("ORIG_HIRE_DATE");
            entity.Property(e => e.PerCurrStudFlag)
                .HasMaxLength(1)
                .HasColumnName("PER_CURR_STUD_FLAG");
            entity.Property(e => e.PrimaryApptNum)
                .HasMaxLength(2)
                .HasColumnName("PRIMARY_APPT_NUM");
            entity.Property(e => e.PrimaryDistNum)
                .HasMaxLength(2)
                .HasColumnName("PRIMARY_DIST_NUM");
            entity.Property(e => e.PrimaryTitle)
                .HasMaxLength(4)
                .HasColumnName("PRIMARY_TITLE");
            entity.Property(e => e.PriorServiceCode)
                .HasMaxLength(1)
                .HasColumnName("PRIOR_SERVICE_CODE");
            entity.Property(e => e.PriorServiceMths)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("PRIOR_SERVICE_MTHS");
            entity.Property(e => e.ProbEndDate).HasColumnName("PROB_END_DATE");
            entity.Property(e => e.RegisterdUnits)
                .HasColumnType("numeric(3, 1)")
                .HasColumnName("REGISTERD_UNITS");
            entity.Property(e => e.SchoolDivision)
                .HasMaxLength(2)
                .HasColumnName("SCHOOL_DIVISION");
            entity.Property(e => e.SeparateDate).HasColumnName("SEPARATE_DATE");
            entity.Property(e => e.SeparateDestin)
                .HasMaxLength(1)
                .HasColumnName("SEPARATE_DESTIN");
            entity.Property(e => e.SeparateReason)
                .HasMaxLength(2)
                .HasColumnName("SEPARATE_REASON");
            entity.Property(e => e.Sexcode)
                .HasMaxLength(1)
                .HasColumnName("SEXCODE");
            entity.Property(e => e.SklAccrThruDate).HasColumnName("SKL_ACCR_THRU_DATE");
            entity.Property(e => e.SpouseName)
                .HasMaxLength(25)
                .HasColumnName("SPOUSE_NAME");
            entity.Property(e => e.SpouseNameRlse)
                .HasMaxLength(1)
                .HasColumnName("SPOUSE_NAME_RLSE");
            entity.Property(e => e.Ssp)
                .HasMaxLength(1)
                .HasColumnName("SSP");
            entity.Property(e => e.SspCareer)
                .HasMaxLength(1)
                .HasColumnName("SSP_CAREER");
            entity.Property(e => e.SspCareerPartialyr)
                .HasMaxLength(1)
                .HasColumnName("SSP_CAREER_PARTIALYR");
            entity.Property(e => e.SspCasual)
                .HasMaxLength(1)
                .HasColumnName("SSP_CASUAL");
            entity.Property(e => e.SspCasualRestricted)
                .HasMaxLength(1)
                .HasColumnName("SSP_CASUAL_RESTRICTED");
            entity.Property(e => e.SspContract)
                .HasMaxLength(1)
                .HasColumnName("SSP_CONTRACT");
            entity.Property(e => e.SspPerDiem)
                .HasMaxLength(1)
                .HasColumnName("SSP_PER_DIEM");
            entity.Property(e => e.StudentStatus)
                .HasMaxLength(1)
                .HasColumnName("STUDENT_STATUS");
            entity.Property(e => e.Supervisor)
                .HasMaxLength(1)
                .HasColumnName("SUPERVISOR");
            entity.Property(e => e.TeachingFaculty)
                .HasMaxLength(1)
                .HasColumnName("TEACHING_FACULTY");
            entity.Property(e => e.UcdAdcCode)
                .HasMaxLength(1)
                .HasColumnName("UCD_ADC_CODE");
            entity.Property(e => e.UcdAdcDate).HasColumnName("UCD_ADC_DATE");
            entity.Property(e => e.UcdAdminDept)
                .HasMaxLength(6)
                .HasColumnName("UCD_ADMIN_DEPT");
            entity.Property(e => e.UcdEmail)
                .HasMaxLength(60)
                .HasColumnName("UCD_EMAIL");
            entity.Property(e => e.UcdMailid)
                .HasMaxLength(32)
                .HasColumnName("UCD_MAILID");
            entity.Property(e => e.UcdPiEligible)
                .HasMaxLength(1)
                .HasColumnName("UCD_PI_ELIGIBLE");
            entity.Property(e => e.UcdPiSource)
                .HasMaxLength(1)
                .HasColumnName("UCD_PI_SOURCE");
            entity.Property(e => e.UcdWorkDept)
                .HasMaxLength(6)
                .HasColumnName("UCD_WORK_DEPT");
            entity.Property(e => e.UcdWorkPhone)
                .HasMaxLength(13)
                .HasColumnName("UCD_WORK_PHONE");
            entity.Property(e => e.Ucdloginid)
                .HasMaxLength(8)
                .HasColumnName("UCDLOGINID");
            entity.Property(e => e.VetDisabStat)
                .HasMaxLength(1)
                .HasColumnName("VET_DISAB_STAT");
            entity.Property(e => e.VetStatus)
                .HasMaxLength(1)
                .HasColumnName("VET_STATUS");
            entity.Property(e => e.VisaEndDate).HasColumnName("VISA_END_DATE");
            entity.Property(e => e.WorkLoc)
                .HasMaxLength(1)
                .HasColumnName("WORK_LOC");
            entity.Property(e => e.WorkSchDiv)
                .HasMaxLength(2)
                .HasColumnName("WORK_SCH_DIV");
            entity.Property(e => e.Wosemp)
                .HasMaxLength(1)
                .HasColumnName("WOSEMP");
        });

        modelBuilder.Entity<EthnicityGender>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("ethnicityGender");

            entity.Property(e => e.EthsexApptDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("ethsex_apptDept");
            entity.Property(e => e.EthsexApptDeptName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("ethsex_apptDeptName");
            entity.Property(e => e.EthsexEthnicity)
                .IsUnicode(false)
                .HasColumnName("ethsex_ethnicity");
            entity.Property(e => e.EthsexExtractDate)
                .HasColumnType("datetime")
                .HasColumnName("ethsex_extractDate");
            entity.Property(e => e.EthsexGender)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("ethsex_gender");
            entity.Property(e => e.EthsexHireDate)
                .HasColumnType("datetime")
                .HasColumnName("ethsex_hireDate");
            entity.Property(e => e.EthsexHomeDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("ethsex_homeDept");
            entity.Property(e => e.EthsexHomeDeptName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("ethsex_homeDeptName");
            entity.Property(e => e.EthsexName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("ethsex_name");
            entity.Property(e => e.EthsexPayRate)
                .HasColumnType("numeric(12, 4)")
                .HasColumnName("ethsex_payRate");
            entity.Property(e => e.EthsexStep)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("ethsex_step");
            entity.Property(e => e.EthsexTitle)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("ethsex_title");
            entity.Property(e => e.EthsexTitleCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("ethsex_titleCode");
        });

        modelBuilder.Entity<Export>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("export");

            entity.Property(e => e.AcctCd)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ACCT_CD");
            entity.Property(e => e.AddlPayFrequency)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ADDL_PAY_FREQUENCY");
            entity.Property(e => e.AddlPayShift)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ADDL_PAY_SHIFT");
            entity.Property(e => e.AddlSeq)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ADDL_SEQ");
            entity.Property(e => e.AddlpayReason)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ADDLPAY_REASON");
            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.CompRatecd)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("COMP_RATECD");
            entity.Property(e => e.CrBtDtm)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DedSubsetGenl)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DED_SUBSET_GENL");
            entity.Property(e => e.DedSubsetId)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DED_SUBSET_ID");
            entity.Property(e => e.DedTaken)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DED_TAKEN");
            entity.Property(e => e.DedTakenGenl)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DED_TAKEN_GENL");
            entity.Property(e => e.Deptid)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DisableDirDep)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DISABLE_DIR_DEP");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("DML_IND");
            entity.Property(e => e.EarningsEndDt)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EARNINGS_END_DT");
            entity.Property(e => e.Effdt)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EFFDT");
            entity.Property(e => e.EmplRcd)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Erncd)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ERNCD");
            entity.Property(e => e.GlPayType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("GL_PAY_TYPE");
            entity.Property(e => e.GoalAmt)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("GOAL_AMT");
            entity.Property(e => e.GoalBal)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("GOAL_BAL");
            entity.Property(e => e.HourlyRt)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("HOURLY_RT");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.Locality)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("LOCALITY");
            entity.Property(e => e.OdsVrsnNbr)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OkToPay)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("OK_TO_PAY");
            entity.Property(e => e.OthHrs)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("OTH_HRS");
            entity.Property(e => e.OthPay)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("OTH_PAY");
            entity.Property(e => e.PayPeriod1)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PAY_PERIOD1");
            entity.Property(e => e.PayPeriod2)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PAY_PERIOD2");
            entity.Property(e => e.PayPeriod3)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PAY_PERIOD3");
            entity.Property(e => e.PayPeriod4)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PAY_PERIOD4");
            entity.Property(e => e.PayPeriod5)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PAY_PERIOD5");
            entity.Property(e => e.PlanType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PLAN_TYPE");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.ProrateAddlPay)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PRORATE_ADDL_PAY");
            entity.Property(e => e.ProrateCuiWeeks)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PRORATE_CUI_WEEKS");
            entity.Property(e => e.RecordSource)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("RECORD_SOURCE");
            entity.Property(e => e.Sepchk)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("SEPCHK");
            entity.Property(e => e.State)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("STATE");
            entity.Property(e => e.TaxMethod)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("TAX_METHOD");
            entity.Property(e => e.TaxPeriods)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("TAX_PERIODS");
            entity.Property(e => e.UpdBtDtm)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<FurloughTarget>(entity =>
        {
            entity.HasKey(e => e.FurloughId).HasName("PK_furlough_target");

            entity.ToTable("furloughTarget");

            entity.Property(e => e.FurloughId).HasColumnName("furlough_ID");
            entity.Property(e => e.FurloughAcct)
                .HasMaxLength(7)
                .IsUnicode(false)
                .HasColumnName("furlough_acct");
            entity.Property(e => e.FurloughBeginDate)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("furlough_begin_date");
            entity.Property(e => e.FurloughChart)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("furlough_chart");
            entity.Property(e => e.FurloughCommittedFySalary)
                .HasDefaultValueSql("((0.0))")
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("furlough_committed_FY_salary");
            entity.Property(e => e.FurloughCommittedNfySalary)
                .HasDefaultValueSql("((0.0))")
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("furlough_committed_NFY_salary");
            entity.Property(e => e.FurloughCumulativeSalary)
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("furlough_cumulative_salary");
            entity.Property(e => e.FurloughCurrentSalary)
                .HasDefaultValueSql("((0.0))")
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("furlough_current_salary");
            entity.Property(e => e.FurloughDeptCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("furlough_dept_code");
            entity.Property(e => e.FurloughDeptName)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("furlough_dept_name");
            entity.Property(e => e.FurloughDos)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("furlough_DOS");
            entity.Property(e => e.FurloughEmpName)
                .HasMaxLength(40)
                .IsUnicode(false)
                .HasColumnName("furlough_emp_name");
            entity.Property(e => e.FurloughEmployeeId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("furlough_employee_id");
            entity.Property(e => e.FurloughEndDate)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("furlough_end_date");
            entity.Property(e => e.FurloughObjConsol)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("furlough_objConsol");
            entity.Property(e => e.FurloughObject)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("furlough_object");
            entity.Property(e => e.FurloughOpFund)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("furlough_OP_fund");
            entity.Property(e => e.FurloughProject)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("furlough_project");
            entity.Property(e => e.FurloughProjectedFySalary)
                .HasComputedColumnSql("(([furlough_cumulative_salary]+[furlough_current_salary])+[furlough_committed_FY_salary])", false)
                .HasColumnType("numeric(12, 4)")
                .HasColumnName("furlough_projected_FY_salary");
            entity.Property(e => e.FurloughProjectedSalary)
                .HasComputedColumnSql("((([furlough_cumulative_salary]+[furlough_current_salary])+[furlough_committed_FY_salary])+[furlough_committed_NFY_salary])", false)
                .HasColumnType("numeric(13, 4)")
                .HasColumnName("furlough_projected_salary");
            entity.Property(e => e.FurloughSubAcct)
                .HasMaxLength(5)
                .IsUnicode(false)
                .HasColumnName("furlough_subAcct");
            entity.Property(e => e.FurloughSubObj)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("furlough_subObj");
            entity.Property(e => e.FurloughTitleCode)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("furlough_title_code");
        });

        modelBuilder.Entity<GoAnywhereLog>(entity =>
        {
            entity.HasKey(e => e.RecordId);

            entity.ToTable("goAnywhereLog");

            entity.Property(e => e.RecordId).HasColumnName("recordId");
            entity.Property(e => e.Action)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("action");
            entity.Property(e => e.FileName)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("fileName");
            entity.Property(e => e.Message)
                .IsUnicode(false)
                .HasColumnName("message");
            entity.Property(e => e.Success).HasColumnName("success");
            entity.Property(e => e.Timestamp)
                .HasColumnType("datetime")
                .HasColumnName("timestamp");
            entity.Property(e => e.User)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("user");
        });

        modelBuilder.Entity<HistServiceCredit>(entity =>
        {
            entity.HasKey(e => e.HistServiceCreditRecordId);

            entity.ToTable("hist_serviceCredit");

            entity.HasIndex(e => e.HistServiceCreditMonthOffset, "attainedDate");

            entity.HasIndex(e => new { e.HistServiceCreditHomeDept, e.HistServiceCreditMonthOffset }, "dept_offset");

            entity.HasIndex(e => e.HistServiceCreditHomeDept, "home_dept");

            entity.HasIndex(e => e.HistServiceCreditRecordId, "recordID");

            entity.HasIndex(e => e.HistServiceCreditSchoolId, "schoolID");

            entity.HasIndex(e => new { e.HistServiceCreditSchoolId, e.HistServiceCreditMonthOffset }, "school_offset");

            entity.Property(e => e.HistServiceCreditRecordId).HasColumnName("hist_serviceCredit_record_ID");
            entity.Property(e => e.HistServiceCreditAccrualDate)
                .HasMaxLength(24)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_accrual_date");
            entity.Property(e => e.HistServiceCreditCaoDisplayName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_cao_display_name");
            entity.Property(e => e.HistServiceCreditCaoMailId)
                .HasMaxLength(32)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_cao_mail_ID");
            entity.Property(e => e.HistServiceCreditCaoMothraId)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_cao_mothra_ID");
            entity.Property(e => e.HistServiceCreditCurrentAcrucode)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_current_acrucode");
            entity.Property(e => e.HistServiceCreditDeptName)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_dept_name");
            entity.Property(e => e.HistServiceCreditEmpName)
                .HasMaxLength(26)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_emp_name");
            entity.Property(e => e.HistServiceCreditEmployeeId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_employee_ID");
            entity.Property(e => e.HistServiceCreditHomeDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_home_dept");
            entity.Property(e => e.HistServiceCreditLastRunDate)
                .HasColumnType("datetime")
                .HasColumnName("hist_serviceCredit_last_run_date");
            entity.Property(e => e.HistServiceCreditMonthOffset).HasColumnName("hist_serviceCredit_month_offset");
            entity.Property(e => e.HistServiceCreditNextAcrucode)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_next_acrucode");
            entity.Property(e => e.HistServiceCreditOriginalHireDate)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_original_hire_date");
            entity.Property(e => e.HistServiceCreditProgram)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_program");
            entity.Property(e => e.HistServiceCreditSchoolId)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_school_ID");
            entity.Property(e => e.HistServiceCreditServiceMonths).HasColumnName("hist_serviceCredit_service_months");
            entity.Property(e => e.HistServiceCreditServiceYears).HasColumnName("hist_serviceCredit_service_years");
            entity.Property(e => e.HistServiceCreditTitle)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("hist_serviceCredit_title");
        });

        modelBuilder.Entity<HistappdisV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("HISTAPPDIS_V");

            entity.Property(e => e.AcademicBasis)
                .HasMaxLength(2)
                .HasColumnName("ACADEMIC_BASIS");
            entity.Property(e => e.ActionCode)
                .HasMaxLength(2)
                .HasColumnName("ACTION_CODE");
            entity.Property(e => e.AddDate).HasColumnName("ADD_DATE");
            entity.Property(e => e.ApptBeginDate).HasColumnName("APPT_BEGIN_DATE");
            entity.Property(e => e.ApptDept)
                .HasMaxLength(6)
                .HasColumnName("APPT_DEPT");
            entity.Property(e => e.ApptDuration)
                .HasMaxLength(1)
                .HasColumnName("APPT_DURATION");
            entity.Property(e => e.ApptEndDate).HasColumnName("APPT_END_DATE");
            entity.Property(e => e.ApptFlsaInd)
                .HasMaxLength(1)
                .HasColumnName("APPT_FLSA_IND");
            entity.Property(e => e.ApptNum)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("APPT_NUM");
            entity.Property(e => e.ApptOffScale)
                .HasMaxLength(1)
                .HasColumnName("APPT_OFF_SCALE");
            entity.Property(e => e.ApptPaidOver)
                .HasMaxLength(2)
                .HasColumnName("APPT_PAID_OVER");
            entity.Property(e => e.ApptRepCode)
                .HasMaxLength(1)
                .HasColumnName("APPT_REP_CODE");
            entity.Property(e => e.ApptSpclHndlg)
                .HasMaxLength(1)
                .HasColumnName("APPT_SPCL_HNDLG");
            entity.Property(e => e.ApptType)
                .HasMaxLength(1)
                .HasColumnName("APPT_TYPE");
            entity.Property(e => e.ApptWosInd)
                .HasMaxLength(1)
                .HasColumnName("APPT_WOS_IND");
            entity.Property(e => e.Comments)
                .HasMaxLength(4000)
                .HasColumnName("COMMENTS");
            entity.Property(e => e.DistDeptCode)
                .HasMaxLength(6)
                .HasColumnName("DIST_DEPT_CODE");
            entity.Property(e => e.DistDos)
                .HasMaxLength(3)
                .HasColumnName("DIST_DOS");
            entity.Property(e => e.DistFte)
                .HasColumnType("numeric(3, 2)")
                .HasColumnName("DIST_FTE");
            entity.Property(e => e.DistNum)
                .HasColumnType("numeric(5, 0)")
                .HasColumnName("DIST_NUM");
            entity.Property(e => e.DistOffAbove)
                .HasMaxLength(1)
                .HasColumnName("DIST_OFF_ABOVE");
            entity.Property(e => e.DistPayrate)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("DIST_PAYRATE");
            entity.Property(e => e.DistPercent)
                .HasColumnType("numeric(5, 4)")
                .HasColumnName("DIST_PERCENT");
            entity.Property(e => e.DistPerq)
                .HasMaxLength(3)
                .HasColumnName("DIST_PERQ");
            entity.Property(e => e.DistStep)
                .HasMaxLength(4)
                .HasColumnName("DIST_STEP");
            entity.Property(e => e.EmployeeId)
                .HasMaxLength(9)
                .HasColumnName("EMPLOYEE_ID");
            entity.Property(e => e.FauAcct)
                .HasMaxLength(7)
                .HasColumnName("FAU_ACCT");
            entity.Property(e => e.FauChart)
                .HasMaxLength(1)
                .HasColumnName("FAU_CHART");
            entity.Property(e => e.FauObject)
                .HasMaxLength(4)
                .HasColumnName("FAU_OBJECT");
            entity.Property(e => e.FauOpFund)
                .HasMaxLength(6)
                .HasColumnName("FAU_OP_FUND");
            entity.Property(e => e.FauOrgCd)
                .HasMaxLength(4)
                .HasColumnName("FAU_ORG_CD");
            entity.Property(e => e.FauProject)
                .HasMaxLength(10)
                .HasColumnName("FAU_PROJECT");
            entity.Property(e => e.FauSubFundGroupCd)
                .HasMaxLength(6)
                .HasColumnName("FAU_SUB_FUND_GROUP_CD");
            entity.Property(e => e.FauSubFundGrpTypCd)
                .HasMaxLength(2)
                .HasColumnName("FAU_SUB_FUND_GRP_TYP_CD");
            entity.Property(e => e.FauSubacct)
                .HasMaxLength(5)
                .HasColumnName("FAU_SUBACCT");
            entity.Property(e => e.FauSubobj)
                .HasMaxLength(3)
                .HasColumnName("FAU_SUBOBJ");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.FixedVarCode)
                .HasMaxLength(1)
                .HasColumnName("FIXED_VAR_CODE");
            entity.Property(e => e.Grade)
                .HasMaxLength(2)
                .HasColumnName("GRADE");
            entity.Property(e => e.HireDate).HasColumnName("HIRE_DATE");
            entity.Property(e => e.HomeDept)
                .HasMaxLength(6)
                .HasColumnName("HOME_DEPT");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.LeaveAcrucode)
                .HasMaxLength(1)
                .HasColumnName("LEAVE_ACRUCODE");
            entity.Property(e => e.PayBeginDate).HasColumnName("PAY_BEGIN_DATE");
            entity.Property(e => e.PayEndDate).HasColumnName("PAY_END_DATE");
            entity.Property(e => e.PayRate)
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("PAY_RATE");
            entity.Property(e => e.PaySchedule)
                .HasMaxLength(2)
                .HasColumnName("PAY_SCHEDULE");
            entity.Property(e => e.PercentFulltime)
                .HasColumnType("numeric(3, 2)")
                .HasColumnName("PERCENT_FULLTIME");
            entity.Property(e => e.PersonnelPgm)
                .HasMaxLength(1)
                .HasColumnName("PERSONNEL_PGM");
            entity.Property(e => e.RangeAdjDuc)
                .HasMaxLength(1)
                .HasColumnName("RANGE_ADJ_DUC");
            entity.Property(e => e.RateCode)
                .HasMaxLength(1)
                .HasColumnName("RATE_CODE");
            entity.Property(e => e.RetirementCode)
                .HasMaxLength(1)
                .HasColumnName("RETIREMENT_CODE");
            entity.Property(e => e.TimeReptCode)
                .HasMaxLength(1)
                .HasColumnName("TIME_REPT_CODE");
            entity.Property(e => e.TitleCode)
                .HasMaxLength(4)
                .HasColumnName("TITLE_CODE");
            entity.Property(e => e.TitleUnitCode)
                .HasMaxLength(2)
                .HasColumnName("TITLE_UNIT_CODE");
            entity.Property(e => e.UcdDistAdcCode)
                .HasMaxLength(1)
                .HasColumnName("UCD_DIST_ADC_CODE");
            entity.Property(e => e.WorkStudyPgm)
                .HasMaxLength(1)
                .HasColumnName("WORK_STUDY_PGM");
        });

        modelBuilder.Entity<HistloaV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("HISTLOA_V");

            entity.Property(e => e.Academic)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC");
            entity.Property(e => e.ApptType)
                .HasMaxLength(1)
                .HasColumnName("APPT_TYPE");
            entity.Property(e => e.EmpName)
                .HasMaxLength(26)
                .HasColumnName("EMP_NAME");
            entity.Property(e => e.EmpStatus)
                .HasMaxLength(1)
                .HasColumnName("EMP_STATUS");
            entity.Property(e => e.EmployeeId)
                .HasMaxLength(9)
                .HasColumnName("EMPLOYEE_ID");
            entity.Property(e => e.HmeDeptName)
                .HasMaxLength(30)
                .HasColumnName("HME_DEPT_NAME");
            entity.Property(e => e.HomeDept)
                .HasMaxLength(6)
                .HasColumnName("HOME_DEPT");
            entity.Property(e => e.LoaBeginDate).HasColumnName("LOA_BEGIN_DATE");
            entity.Property(e => e.LoaReturnDate).HasColumnName("LOA_RETURN_DATE");
            entity.Property(e => e.LoaStatusInd)
                .HasMaxLength(1)
                .HasColumnName("LOA_STATUS_IND");
            entity.Property(e => e.LoaTypeCode)
                .HasMaxLength(2)
                .HasColumnName("LOA_TYPE_CODE");
            entity.Property(e => e.PersonalPgmCd)
                .HasMaxLength(1)
                .HasColumnName("PERSONAL_PGM_CD");
            entity.Property(e => e.RepCode)
                .HasMaxLength(1)
                .HasColumnName("REP_CODE");
            entity.Property(e => e.TitleCode)
                .HasMaxLength(4)
                .HasColumnName("TITLE_CODE");
            entity.Property(e => e.TitleUnitCode)
                .HasMaxLength(2)
                .HasColumnName("TITLE_UNIT_CODE");
            entity.Property(e => e.UcdSchoolDivision)
                .HasMaxLength(2)
                .HasColumnName("UCD_SCHOOL_DIVISION");
        });

        modelBuilder.Entity<JobOverride>(entity =>
        {
            entity.HasKey(e => e.RecordId).HasName("PK_jobStatusOverride");

            entity.ToTable("jobOverride");

            entity.Property(e => e.RecordId).HasColumnName("recordID");
            entity.Property(e => e.AddedBy)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("addedBy");
            entity.Property(e => e.AddedOn)
                .HasColumnType("datetime")
                .HasColumnName("addedOn");
            entity.Property(e => e.Comment)
                .IsUnicode(false)
                .HasColumnName("comment");
            entity.Property(e => e.Deptid)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("deptid");
            entity.Property(e => e.Effdt)
                .HasColumnType("datetime")
                .HasColumnName("effdt");
            entity.Property(e => e.Effseq).HasColumnName("effseq");
            entity.Property(e => e.EmplRcd).HasColumnName("empl_rcd");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("emplid");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("jobcode");
            entity.Property(e => e.Jobstatus)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("jobstatus");
            entity.Property(e => e.LastmodifiedBy)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("lastmodifiedBy");
            entity.Property(e => e.LastmodifiedOn)
                .HasColumnType("datetime")
                .HasColumnName("lastmodifiedOn");
        });

        modelBuilder.Entity<OdsEmployeeFlagsDV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("ODS_EMPLOYEE_FLAGS_D_V");

            entity.HasIndex(e => e.EmpId, "ucpathods_ods_employee_flags_emplid");

            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FEDERATION_FLG");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FLG");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_SENATE_FLG");
            entity.Property(e => e.EmpAcdmcStdtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_STDT_FLG");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_FACULTY_FLG");
            entity.Property(e => e.EmpId)
                .HasMaxLength(11)
                .HasColumnName("EMP_ID");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_LADDER_RANK_FLG");
            entity.Property(e => e.EmpMgrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MGR_FLG");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_FLG");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CASUAL_FLG");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CNTRCT_FLG");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_FLG");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_SENIOR_MGMT_FLG");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_FLG");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_FLG");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_RESTRICTED_FLG");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CNTRCT_FLG");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLG");
            entity.Property(e => e.EmpSspFloaterFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLOATER_FLG");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_PER_DIEM_FLG");
            entity.Property(e => e.EmpSupvrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SUPVR_FLG");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_TEACHING_FACULTY_FLG");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(11)
                .HasColumnName("EMP_WOSEMP_FLG");
            entity.Property(e => e.FlagsSvmPrimary)
                .HasMaxLength(2)
                .HasColumnName("FLAGS__SVM_PRIMARY");
            entity.Property(e => e.FlagsSvmSeqNum).HasColumnName("FLAGS__SVM_SEQ_NUM");
            entity.Property(e => e.LoadDt).HasColumnName("LOAD_DT");
            entity.Property(e => e.LoadId)
                .HasMaxLength(32)
                .HasColumnName("LOAD_ID");
        });

        modelBuilder.Entity<Prj2EmpidToPpsid>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PRJ2_EMPID_TO_PPSID");

            entity.Property(e => e.Column10)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 10");
            entity.Property(e => e.Column11)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 11");
            entity.Property(e => e.Column12)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 12");
            entity.Property(e => e.Column13)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 13");
            entity.Property(e => e.Column3)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 3");
            entity.Property(e => e.Column4)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 4");
            entity.Property(e => e.Column5)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 5");
            entity.Property(e => e.Column6)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 6");
            entity.Property(e => e.Column7)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 7");
            entity.Property(e => e.Column8)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 8");
            entity.Property(e => e.Column9)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("Column 9");
            entity.Property(e => e.Emplid)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("EMPLID");
            entity.Property(e => e.PpsId)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("PPS_ID");
            entity.Property(e => e.UcpathName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("UCPath_NAME");
        });

        modelBuilder.Entity<PsAcctCdTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ACCT_CD_TBL_V");

            entity.Property(e => e.Account)
                .HasMaxLength(10)
                .HasColumnName("ACCOUNT");
            entity.Property(e => e.AcctCd)
                .HasMaxLength(25)
                .HasColumnName("ACCT_CD");
            entity.Property(e => e.ActivityId)
                .HasMaxLength(15)
                .HasColumnName("ACTIVITY_ID");
            entity.Property(e => e.Affiliate)
                .HasMaxLength(5)
                .HasColumnName("AFFILIATE");
            entity.Property(e => e.AffiliateIntra1)
                .HasMaxLength(10)
                .HasColumnName("AFFILIATE_INTRA1");
            entity.Property(e => e.AffiliateIntra2)
                .HasMaxLength(10)
                .HasColumnName("AFFILIATE_INTRA2");
            entity.Property(e => e.Altacct)
                .HasMaxLength(10)
                .HasColumnName("ALTACCT");
            entity.Property(e => e.BudgetRef)
                .HasMaxLength(8)
                .HasColumnName("BUDGET_REF");
            entity.Property(e => e.BusinessUnitPc)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT_PC");
            entity.Property(e => e.Chartfield1)
                .HasMaxLength(10)
                .HasColumnName("CHARTFIELD1");
            entity.Property(e => e.Chartfield2)
                .HasMaxLength(10)
                .HasColumnName("CHARTFIELD2");
            entity.Property(e => e.Chartfield3)
                .HasMaxLength(10)
                .HasColumnName("CHARTFIELD3");
            entity.Property(e => e.ClassFld)
                .HasMaxLength(5)
                .HasColumnName("CLASS_FLD");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DeptidCf)
                .HasMaxLength(10)
                .HasColumnName("DEPTID_CF");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DirectCharge)
                .HasMaxLength(1)
                .HasColumnName("DIRECT_CHARGE");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EncumbAccount)
                .HasMaxLength(10)
                .HasColumnName("ENCUMB_ACCOUNT");
            entity.Property(e => e.FdmHash)
                .HasMaxLength(31)
                .HasColumnName("FDM_HASH");
            entity.Property(e => e.FundCode)
                .HasMaxLength(5)
                .HasColumnName("FUND_CODE");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OperatingUnit)
                .HasMaxLength(8)
                .HasColumnName("OPERATING_UNIT");
            entity.Property(e => e.PreEncumbAccount)
                .HasMaxLength(10)
                .HasColumnName("PRE_ENCUMB_ACCOUNT");
            entity.Property(e => e.Product)
                .HasMaxLength(6)
                .HasColumnName("PRODUCT");
            entity.Property(e => e.ProgramCode)
                .HasMaxLength(5)
                .HasColumnName("PROGRAM_CODE");
            entity.Property(e => e.ProjectId)
                .HasMaxLength(15)
                .HasColumnName("PROJECT_ID");
            entity.Property(e => e.ProrateLiability)
                .HasMaxLength(1)
                .HasColumnName("PRORATE_LIABILITY");
            entity.Property(e => e.ResourceCategory)
                .HasMaxLength(5)
                .HasColumnName("RESOURCE_CATEGORY");
            entity.Property(e => e.ResourceSubCat)
                .HasMaxLength(5)
                .HasColumnName("RESOURCE_SUB_CAT");
            entity.Property(e => e.ResourceType)
                .HasMaxLength(5)
                .HasColumnName("RESOURCE_TYPE");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsActionTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ACTION_TBL_V");

            entity.HasIndex(e => e.Action, "ucpathods_ps_action_key");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDescr)
                .HasMaxLength(50)
                .HasColumnName("ACTION_DESCR");
            entity.Property(e => e.ActionDescrshort)
                .HasMaxLength(30)
                .HasColumnName("ACTION_DESCRSHORT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.HrActionType)
                .HasMaxLength(1)
                .HasColumnName("HR_ACTION_TYPE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.Objectownerid)
                .HasMaxLength(4)
                .HasColumnName("OBJECTOWNERID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PsActionSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PS_ACTION__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsActionSvmSeqMrf).HasColumnName("PS_ACTION__SVM_SEQ_MRF");
            entity.Property(e => e.PsActionSvmSeqNum).HasColumnName("PS_ACTION__SVM_SEQ_NUM");
            entity.Property(e => e.SystemDataFlg)
                .HasMaxLength(1)
                .HasColumnName("SYSTEM_DATA_FLG");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsActnReasonTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ACTN_REASON_TBL_V");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionReason)
                .HasMaxLength(3)
                .HasColumnName("ACTION_REASON");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.HrActionType)
                .HasMaxLength(1)
                .HasColumnName("HR_ACTION_TYPE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.Objectownerid)
                .HasMaxLength(4)
                .HasColumnName("OBJECTOWNERID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PsActnRsnSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PS_ACTN_RSN__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsActnRsnSvmSeqMrf).HasColumnName("PS_ACTN_RSN__SVM_SEQ_MRF");
            entity.Property(e => e.PsActnRsnSvmSeqNum).HasColumnName("PS_ACTN_RSN__SVM_SEQ_NUM");
            entity.Property(e => e.SystemDataFlg)
                .HasMaxLength(1)
                .HasColumnName("SYSTEM_DATA_FLG");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsAddlPayDataV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ADDL_PAY_DATA_V");

            entity.Property(e => e.AcctCd)
                .HasMaxLength(25)
                .HasColumnName("ACCT_CD");
            entity.Property(e => e.AddlPayFrequency)
                .HasMaxLength(1)
                .HasColumnName("ADDL_PAY_FREQUENCY");
            entity.Property(e => e.AddlPayShift)
                .HasMaxLength(1)
                .HasColumnName("ADDL_PAY_SHIFT");
            entity.Property(e => e.AddlSeq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ADDL_SEQ");
            entity.Property(e => e.AddlpayReason)
                .HasMaxLength(3)
                .HasColumnName("ADDLPAY_REASON");
            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.CompRatecd)
                .HasMaxLength(6)
                .HasColumnName("COMP_RATECD");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DedSubsetGenl)
                .HasMaxLength(3)
                .HasColumnName("DED_SUBSET_GENL");
            entity.Property(e => e.DedSubsetId)
                .HasMaxLength(3)
                .HasColumnName("DED_SUBSET_ID");
            entity.Property(e => e.DedTaken)
                .HasMaxLength(1)
                .HasColumnName("DED_TAKEN");
            entity.Property(e => e.DedTakenGenl)
                .HasMaxLength(1)
                .HasColumnName("DED_TAKEN_GENL");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DisableDirDep)
                .HasMaxLength(1)
                .HasColumnName("DISABLE_DIR_DEP");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EarningsEndDt).HasColumnName("EARNINGS_END_DT");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Erncd)
                .HasMaxLength(3)
                .HasColumnName("ERNCD");
            entity.Property(e => e.GlPayType)
                .HasMaxLength(6)
                .HasColumnName("GL_PAY_TYPE");
            entity.Property(e => e.GoalAmt)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("GOAL_AMT");
            entity.Property(e => e.GoalBal)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("GOAL_BAL");
            entity.Property(e => e.HourlyRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("HOURLY_RT");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.Locality)
                .HasMaxLength(10)
                .HasColumnName("LOCALITY");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OkToPay)
                .HasMaxLength(1)
                .HasColumnName("OK_TO_PAY");
            entity.Property(e => e.OthHrs)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("OTH_HRS");
            entity.Property(e => e.OthPay)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("OTH_PAY");
            entity.Property(e => e.PayPeriod1)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD1");
            entity.Property(e => e.PayPeriod2)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD2");
            entity.Property(e => e.PayPeriod3)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD3");
            entity.Property(e => e.PayPeriod4)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD4");
            entity.Property(e => e.PayPeriod5)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD5");
            entity.Property(e => e.PlanType)
                .HasMaxLength(2)
                .HasColumnName("PLAN_TYPE");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.ProrateAddlPay)
                .HasMaxLength(1)
                .HasColumnName("PRORATE_ADDL_PAY");
            entity.Property(e => e.ProrateCuiWeeks)
                .HasMaxLength(1)
                .HasColumnName("PRORATE_CUI_WEEKS");
            entity.Property(e => e.PsAddlPaySvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PS_ADDL_PAY__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsAddlPaySvmSeqMrf).HasColumnName("PS_ADDL_PAY__SVM_SEQ_MRF");
            entity.Property(e => e.PsAddlPaySvmSeqNum).HasColumnName("PS_ADDL_PAY__SVM_SEQ_NUM");
            entity.Property(e => e.RecordSource)
                .HasMaxLength(1)
                .HasColumnName("RECORD_SOURCE");
            entity.Property(e => e.Sepchk)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("SEPCHK");
            entity.Property(e => e.State)
                .HasMaxLength(6)
                .HasColumnName("STATE");
            entity.Property(e => e.TaxMethod)
                .HasMaxLength(1)
                .HasColumnName("TAX_METHOD");
            entity.Property(e => e.TaxPeriods)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("TAX_PERIODS");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsAddressTypTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ADDRESS_TYP_TBL_V");

            entity.Property(e => e.AddrTypeDescr)
                .HasMaxLength(30)
                .HasColumnName("ADDR_TYPE_DESCR");
            entity.Property(e => e.AddrTypeShort)
                .HasMaxLength(15)
                .HasColumnName("ADDR_TYPE_SHORT");
            entity.Property(e => e.AddressType)
                .HasMaxLength(4)
                .HasColumnName("ADDRESS_TYPE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DataTypeCd)
                .HasMaxLength(1)
                .HasColumnName("DATA_TYPE_CD");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OrderBySeq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ORDER_BY_SEQ");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsAddressesV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ADDRESSES_V");

            entity.Property(e => e.Address1)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS1");
            entity.Property(e => e.Address2)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS2");
            entity.Property(e => e.Address3)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS3");
            entity.Property(e => e.Address4)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS4");
            entity.Property(e => e.AddressSvmPrimary)
                .HasMaxLength(2)
                .HasColumnName("ADDRESS__SVM_PRIMARY");
            entity.Property(e => e.AddressSvmSeqMrf).HasColumnName("ADDRESS__SVM_SEQ_MRF");
            entity.Property(e => e.AddressSvmSeqNum).HasColumnName("ADDRESS__SVM_SEQ_NUM");
            entity.Property(e => e.AddressType)
                .HasMaxLength(4)
                .HasColumnName("ADDRESS_TYPE");
            entity.Property(e => e.City)
                .HasMaxLength(30)
                .HasColumnName("CITY");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.County)
                .HasMaxLength(30)
                .HasColumnName("COUNTY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.HouseType)
                .HasMaxLength(2)
                .HasColumnName("HOUSE_TYPE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Postal)
                .HasMaxLength(12)
                .HasColumnName("POSTAL");
            entity.Property(e => e.RegRegion)
                .HasMaxLength(5)
                .HasColumnName("REG_REGION");
            entity.Property(e => e.State)
                .HasMaxLength(6)
                .HasColumnName("STATE");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsCitizenStsTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_CITIZEN_STS_TBL_V");

            entity.Property(e => e.CitizenshipStatus)
                .HasMaxLength(1)
                .HasColumnName("CITIZENSHIP_STATUS");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsCitizenshipV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_CITIZENSHIP_V");

            entity.HasIndex(e => e.Emplid, "ucpathods_ps_citizenship_emplid");

            entity.Property(e => e.CitizenSvmPrimary)
                .HasMaxLength(2)
                .HasColumnName("CITIZEN__SVM_PRIMARY");
            entity.Property(e => e.CitizenSvmSeqMrf).HasColumnName("CITIZEN__SVM_SEQ_MRF");
            entity.Property(e => e.CitizenSvmSeqNum).HasColumnName("CITIZEN__SVM_SEQ_NUM");
            entity.Property(e => e.CitizenshipStatus)
                .HasMaxLength(1)
                .HasColumnName("CITIZENSHIP_STATUS");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DependentId)
                .HasMaxLength(2)
                .HasColumnName("DEPENDENT_ID");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsCompRatecdTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_COMP_RATECD_TBL_V");

            entity.Property(e => e.CmpCalcBy)
                .HasMaxLength(2)
                .HasColumnName("CMP_CALC_BY");
            entity.Property(e => e.CmpNonUpdInd)
                .HasMaxLength(1)
                .HasColumnName("CMP_NON_UPD_IND");
            entity.Property(e => e.CmpPayableSw)
                .HasMaxLength(1)
                .HasColumnName("CMP_PAYABLE_SW");
            entity.Property(e => e.CompBasePaySw)
                .HasMaxLength(1)
                .HasColumnName("COMP_BASE_PAY_SW");
            entity.Property(e => e.CompFrequency)
                .HasMaxLength(5)
                .HasColumnName("COMP_FREQUENCY");
            entity.Property(e => e.CompPct)
                .HasColumnType("numeric(6, 3)")
                .HasColumnName("COMP_PCT");
            entity.Property(e => e.CompRateType)
                .HasMaxLength(2)
                .HasColumnName("COMP_RATE_TYPE");
            entity.Property(e => e.CompRatecd)
                .HasMaxLength(6)
                .HasColumnName("COMP_RATECD");
            entity.Property(e => e.Comprate)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("COMPRATE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.CurrencyCd)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Erncd)
                .HasMaxLength(3)
                .HasColumnName("ERNCD");
            entity.Property(e => e.FteIndicator)
                .HasMaxLength(1)
                .HasColumnName("FTE_INDICATOR");
            entity.Property(e => e.LookupId)
                .HasMaxLength(15)
                .HasColumnName("LOOKUP_ID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.RateCodeClass)
                .HasMaxLength(6)
                .HasColumnName("RATE_CODE_CLASS");
            entity.Property(e => e.SalPkgWarn)
                .HasMaxLength(1)
                .HasColumnName("SAL_PKG_WARN");
            entity.Property(e => e.SeniorityCalc)
                .HasMaxLength(1)
                .HasColumnName("SENIORITY_CALC");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UseHighestRtSw)
                .HasMaxLength(1)
                .HasColumnName("USE_HIGHEST_RT_SW");
        });

        modelBuilder.Entity<PsCompensationV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_COMPENSATION_V");

            entity.Property(e => e.ChangeAmt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("CHANGE_AMT");
            entity.Property(e => e.ChangePct)
                .HasColumnType("numeric(6, 3)")
                .HasColumnName("CHANGE_PCT");
            entity.Property(e => e.ChangePts)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("CHANGE_PTS");
            entity.Property(e => e.CmpSrcInd)
                .HasMaxLength(1)
                .HasColumnName("CMP_SRC_IND");
            entity.Property(e => e.CompEffseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("COMP_EFFSEQ");
            entity.Property(e => e.CompFrequency)
                .HasMaxLength(5)
                .HasColumnName("COMP_FREQUENCY");
            entity.Property(e => e.CompPct)
                .HasColumnType("numeric(6, 3)")
                .HasColumnName("COMP_PCT");
            entity.Property(e => e.CompRatePoints)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("COMP_RATE_POINTS");
            entity.Property(e => e.CompRatecd)
                .HasMaxLength(6)
                .HasColumnName("COMP_RATECD");
            entity.Property(e => e.Comprate)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("COMPRATE");
            entity.Property(e => e.ConvertComprt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("CONVERT_COMPRT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.CurrencyCd)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Effseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EFFSEQ");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.FteIndicator)
                .HasMaxLength(1)
                .HasColumnName("FTE_INDICATOR");
            entity.Property(e => e.ManualSw)
                .HasMaxLength(1)
                .HasColumnName("MANUAL_SW");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.RateCodeGroup)
                .HasMaxLength(6)
                .HasColumnName("RATE_CODE_GROUP");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsCountryTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_COUNTRY_TBL_V");

            entity.Property(e => e.AddrValidat)
                .HasMaxLength(1)
                .HasColumnName("ADDR_VALIDAT");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.Country2char)
                .HasMaxLength(2)
                .HasColumnName("COUNTRY_2CHAR");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EoAddrValClass)
                .HasMaxLength(30)
                .HasColumnName("EO_ADDR_VAL_CLASS");
            entity.Property(e => e.EoAddrValMethod)
                .HasMaxLength(32)
                .HasColumnName("EO_ADDR_VAL_METHOD");
            entity.Property(e => e.EoAddrValPath)
                .HasMaxLength(254)
                .HasColumnName("EO_ADDR_VAL_PATH");
            entity.Property(e => e.EoSecPageName)
                .HasMaxLength(18)
                .HasColumnName("EO_SEC_PAGE_NAME");
            entity.Property(e => e.EuMemberState)
                .HasMaxLength(1)
                .HasColumnName("EU_MEMBER_STATE");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PostSrchAvail)
                .HasMaxLength(1)
                .HasColumnName("POST_SRCH_AVAIL");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsDeptBudgetDtV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_DEPT_BUDGET_DT_V");

            entity.Property(e => e.AcctCdDed)
                .HasMaxLength(25)
                .HasColumnName("ACCT_CD_DED");
            entity.Property(e => e.AcctCdTax)
                .HasMaxLength(25)
                .HasColumnName("ACCT_CD_TAX");
            entity.Property(e => e.BudgetBeginDt).HasColumnName("BUDGET_BEGIN_DT");
            entity.Property(e => e.BudgetCapIndc)
                .HasMaxLength(1)
                .HasColumnName("BUDGET_CAP_INDC");
            entity.Property(e => e.BudgetEndDt).HasColumnName("BUDGET_END_DT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DefaultFundOptn)
                .HasMaxLength(1)
                .HasColumnName("DEFAULT_FUND_OPTN");
            entity.Property(e => e.DeptOffsetGrp)
                .HasMaxLength(5)
                .HasColumnName("DEPT_OFFSET_GRP");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.FiscalYear)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("FISCAL_YEAR");
            entity.Property(e => e.FundEndDtDed).HasColumnName("FUND_END_DT_DED");
            entity.Property(e => e.FundEndDtTax).HasColumnName("FUND_END_DT_TAX");
            entity.Property(e => e.HpDedAcct)
                .HasMaxLength(1)
                .HasColumnName("HP_DED_ACCT");
            entity.Property(e => e.HpDfltFndDtFlg)
                .HasMaxLength(1)
                .HasColumnName("HP_DFLT_FND_DT_FLG");
            entity.Property(e => e.HpErnAcct)
                .HasMaxLength(1)
                .HasColumnName("HP_ERN_ACCT");
            entity.Property(e => e.HpFringeGroup)
                .HasMaxLength(5)
                .HasColumnName("HP_FRINGE_GROUP");
            entity.Property(e => e.HpTaxAcct)
                .HasMaxLength(1)
                .HasColumnName("HP_TAX_ACCT");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsDeptBudgetErnV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_DEPT_BUDGET_ERN_V");

            entity.HasIndex(e => e.PositionNbr, "ucpathods_ps_dept_budget_ern_position_nbr");

            entity.Property(e => e.AcctCd)
                .HasMaxLength(25)
                .HasColumnName("ACCT_CD");
            entity.Property(e => e.BudgetAmt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("BUDGET_AMT");
            entity.Property(e => e.BudgetSeq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("BUDGET_SEQ");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DistPct)
                .HasColumnType("numeric(6, 3)")
                .HasColumnName("DIST_PCT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Effseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EFFSEQ");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Erncd)
                .HasMaxLength(3)
                .HasColumnName("ERNCD");
            entity.Property(e => e.FiscalYear)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("FISCAL_YEAR");
            entity.Property(e => e.FundingEndDt).HasColumnName("FUNDING_END_DT");
            entity.Property(e => e.GlPayType)
                .HasMaxLength(6)
                .HasColumnName("GL_PAY_TYPE");
            entity.Property(e => e.HpExcess)
                .HasMaxLength(1)
                .HasColumnName("HP_EXCESS");
            entity.Property(e => e.HpFringeGroup)
                .HasMaxLength(5)
                .HasColumnName("HP_FRINGE_GROUP");
            entity.Property(e => e.HpRedirectAcct)
                .HasMaxLength(25)
                .HasColumnName("HP_REDIRECT_ACCT");
            entity.Property(e => e.HpUsedDistributn)
                .HasMaxLength(1)
                .HasColumnName("HP_USED_DISTRIBUTN");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.MonthlyRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("MONTHLY_RT");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PercentEffort)
                .HasColumnType("numeric(5, 2)")
                .HasColumnName("PERCENT_EFFORT");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PositionPoolId)
                .HasMaxLength(3)
                .HasColumnName("POSITION_POOL_ID");
            entity.Property(e => e.PsDeptBudgetErnSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PS_DEPT_BUDGET_ERN__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsDeptBudgetErnSvmSeqMrf).HasColumnName("PS_DEPT_BUDGET_ERN__SVM_SEQ_MRF");
            entity.Property(e => e.PsDeptBudgetErnSvmSeqNum).HasColumnName("PS_DEPT_BUDGET_ERN__SVM_SEQ_NUM");
            entity.Property(e => e.RequestId)
                .HasMaxLength(10)
                .HasColumnName("REQUEST_ID");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.SetidJobcode)
                .HasMaxLength(5)
                .HasColumnName("SETID_JOBCODE");
            entity.Property(e => e.UcCaprate)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("UC_CAPRATE");
            entity.Property(e => e.UcCaprateFteYr)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_CAPRATE_FTE_YR");
            entity.Property(e => e.UcCaptype)
                .HasMaxLength(3)
                .HasColumnName("UC_CAPTYPE");
            entity.Property(e => e.UcPercentEffort)
                .HasColumnType("numeric(9, 6)")
                .HasColumnName("UC_PERCENT_EFFORT");
            entity.Property(e => e.UcPercentPay)
                .HasColumnType("numeric(9, 6)")
                .HasColumnName("UC_PERCENT_PAY");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsDeptTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_DEPT_TBL_V");

            entity.Property(e => e.AccountingOwner)
                .HasMaxLength(30)
                .HasColumnName("ACCOUNTING_OWNER");
            entity.Property(e => e.BudgetDeptid)
                .HasMaxLength(10)
                .HasColumnName("BUDGET_DEPTID");
            entity.Property(e => e.BudgetLvl)
                .HasMaxLength(1)
                .HasColumnName("BUDGET_LVL");
            entity.Property(e => e.BudgetYrEndDt)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("BUDGET_YR_END_DT");
            entity.Property(e => e.Company)
                .HasMaxLength(3)
                .HasColumnName("COMPANY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DeptTenureFlg)
                .HasMaxLength(1)
                .HasColumnName("DEPT_TENURE_FLG");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Eeo4Function)
                .HasMaxLength(2)
                .HasColumnName("EEO4_FUNCTION");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Estabid)
                .HasMaxLength(12)
                .HasColumnName("ESTABID");
            entity.Property(e => e.FteEditIndc)
                .HasMaxLength(1)
                .HasColumnName("FTE_EDIT_INDC");
            entity.Property(e => e.GlExpense)
                .HasMaxLength(35)
                .HasColumnName("GL_EXPENSE");
            entity.Property(e => e.Location)
                .HasMaxLength(10)
                .HasColumnName("LOCATION");
            entity.Property(e => e.ManagerId)
                .HasMaxLength(11)
                .HasColumnName("MANAGER_ID");
            entity.Property(e => e.ManagerName)
                .HasMaxLength(30)
                .HasColumnName("MANAGER_NAME");
            entity.Property(e => e.ManagerPosn)
                .HasMaxLength(8)
                .HasColumnName("MANAGER_POSN");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Riskcd)
                .HasMaxLength(6)
                .HasColumnName("RISKCD");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.SetidLocation)
                .HasMaxLength(5)
                .HasColumnName("SETID_LOCATION");
            entity.Property(e => e.TaxLocationCd)
                .HasMaxLength(10)
                .HasColumnName("TAX_LOCATION_CD");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UseBudgets)
                .HasMaxLength(1)
                .HasColumnName("USE_BUDGETS");
            entity.Property(e => e.UseDistribution)
                .HasMaxLength(1)
                .HasColumnName("USE_DISTRIBUTION");
            entity.Property(e => e.UseEncumbrances)
                .HasMaxLength(1)
                .HasColumnName("USE_ENCUMBRANCES");
        });

        modelBuilder.Entity<PsDiversEthnicV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_DIVERS_ETHNIC_V");

            entity.Property(e => e.ApsEcNdsAus)
                .HasMaxLength(1)
                .HasColumnName("APS_EC_NDS_AUS");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EthnicGrpCd)
                .HasMaxLength(8)
                .HasColumnName("ETHNIC_GRP_CD");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PrimaryIndicator)
                .HasMaxLength(1)
                .HasColumnName("PRIMARY_INDICATOR");
            entity.Property(e => e.RegRegion)
                .HasMaxLength(5)
                .HasColumnName("REG_REGION");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsEarningsBalV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_EARNINGS_BAL_V");

            entity.Property(e => e.BalanceId)
                .HasMaxLength(2)
                .HasColumnName("BALANCE_ID");
            entity.Property(e => e.BalancePeriod)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("BALANCE_PERIOD");
            entity.Property(e => e.BalanceQtr)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("BALANCE_QTR");
            entity.Property(e => e.BalanceYear)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("BALANCE_YEAR");
            entity.Property(e => e.Company)
                .HasMaxLength(3)
                .HasColumnName("COMPANY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Erncd)
                .HasMaxLength(3)
                .HasColumnName("ERNCD");
            entity.Property(e => e.GrsMtd)
                .HasColumnType("numeric(13, 2)")
                .HasColumnName("GRS_MTD");
            entity.Property(e => e.GrsQtd)
                .HasColumnType("numeric(13, 2)")
                .HasColumnName("GRS_QTD");
            entity.Property(e => e.GrsYtd)
                .HasColumnType("numeric(13, 2)")
                .HasColumnName("GRS_YTD");
            entity.Property(e => e.HrsMtd)
                .HasColumnType("numeric(8, 2)")
                .HasColumnName("HRS_MTD");
            entity.Property(e => e.HrsQtd)
                .HasColumnType("numeric(8, 2)")
                .HasColumnName("HRS_QTD");
            entity.Property(e => e.HrsYtd)
                .HasColumnType("numeric(8, 2)")
                .HasColumnName("HRS_YTD");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.SpclBalance)
                .HasMaxLength(1)
                .HasColumnName("SPCL_BALANCE");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsEarningsTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_EARNINGS_TBL_V");

            entity.Property(e => e.AddDe)
                .HasMaxLength(1)
                .HasColumnName("ADD_DE");
            entity.Property(e => e.AddGross)
                .HasMaxLength(1)
                .HasColumnName("ADD_GROSS");
            entity.Property(e => e.AllowEmpltype)
                .HasMaxLength(1)
                .HasColumnName("ALLOW_EMPLTYPE");
            entity.Property(e => e.AmtOrHours)
                .HasMaxLength(1)
                .HasColumnName("AMT_OR_HOURS");
            entity.Property(e => e.BasedOnAccErncd)
                .HasMaxLength(3)
                .HasColumnName("BASED_ON_ACC_ERNCD");
            entity.Property(e => e.BasedOnErncd)
                .HasMaxLength(3)
                .HasColumnName("BASED_ON_ERNCD");
            entity.Property(e => e.BasedOnType)
                .HasMaxLength(1)
                .HasColumnName("BASED_ON_TYPE");
            entity.Property(e => e.BudgetEffect)
                .HasMaxLength(1)
                .HasColumnName("BUDGET_EFFECT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DedcdPayback)
                .HasMaxLength(6)
                .HasColumnName("DEDCD_PAYBACK");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EarnFlatAmt)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("EARN_FLAT_AMT");
            entity.Property(e => e.EarnYtdMax)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("EARN_YTD_MAX");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EffectOnFlsa)
                .HasMaxLength(1)
                .HasColumnName("EFFECT_ON_FLSA");
            entity.Property(e => e.EligForRetropay)
                .HasMaxLength(1)
                .HasColumnName("ELIG_FOR_RETROPAY");
            entity.Property(e => e.ErnSequence)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ERN_SEQUENCE");
            entity.Property(e => e.Erncd)
                .HasMaxLength(3)
                .HasColumnName("ERNCD");
            entity.Property(e => e.FactorErnAdj)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("FACTOR_ERN_ADJ");
            entity.Property(e => e.FactorHrsAdj)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("FACTOR_HRS_ADJ");
            entity.Property(e => e.FactorMult)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("FACTOR_MULT");
            entity.Property(e => e.FactorRateAdj)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("FACTOR_RATE_ADJ");
            entity.Property(e => e.FlsaCategory)
                .HasMaxLength(1)
                .HasColumnName("FLSA_CATEGORY");
            entity.Property(e => e.GlExpense)
                .HasMaxLength(35)
                .HasColumnName("GL_EXPENSE");
            entity.Property(e => e.HrlyRtMaximum)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("HRLY_RT_MAXIMUM");
            entity.Property(e => e.HrsDistSw)
                .HasMaxLength(1)
                .HasColumnName("HRS_DIST_SW");
            entity.Property(e => e.HrsOnly)
                .HasMaxLength(1)
                .HasColumnName("HRS_ONLY");
            entity.Property(e => e.IncomeCd1042)
                .HasMaxLength(2)
                .HasColumnName("INCOME_CD_1042");
            entity.Property(e => e.MaintainBalances)
                .HasMaxLength(1)
                .HasColumnName("MAINTAIN_BALANCES");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PaymentType)
                .HasMaxLength(1)
                .HasColumnName("PAYMENT_TYPE");
            entity.Property(e => e.PerunitOvrRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("PERUNIT_OVR_RT");
            entity.Property(e => e.PnaUseSglEmpl)
                .HasMaxLength(1)
                .HasColumnName("PNA_USE_SGL_EMPL");
            entity.Property(e => e.RegPayIncluded)
                .HasMaxLength(1)
                .HasColumnName("REG_PAY_INCLUDED");
            entity.Property(e => e.ShiftDiffElig)
                .HasMaxLength(1)
                .HasColumnName("SHIFT_DIFF_ELIG");
            entity.Property(e => e.SpecCalcRtn)
                .HasMaxLength(1)
                .HasColumnName("SPEC_CALC_RTN");
            entity.Property(e => e.SubjectFica)
                .HasMaxLength(1)
                .HasColumnName("SUBJECT_FICA");
            entity.Property(e => e.SubjectFut)
                .HasMaxLength(1)
                .HasColumnName("SUBJECT_FUT");
            entity.Property(e => e.SubjectFwt)
                .HasMaxLength(1)
                .HasColumnName("SUBJECT_FWT");
            entity.Property(e => e.SubjectReg)
                .HasMaxLength(1)
                .HasColumnName("SUBJECT_REG");
            entity.Property(e => e.SubtractEarns)
                .HasMaxLength(1)
                .HasColumnName("SUBTRACT_EARNS");
            entity.Property(e => e.TaxGrsCompnt)
                .HasMaxLength(5)
                .HasColumnName("TAX_GRS_COMPNT");
            entity.Property(e => e.TaxMethod)
                .HasMaxLength(1)
                .HasColumnName("TAX_METHOD");
            entity.Property(e => e.TipsCategory)
                .HasMaxLength(1)
                .HasColumnName("TIPS_CATEGORY");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UsedToPayRetro)
                .HasMaxLength(1)
                .HasColumnName("USED_TO_PAY_RETRO");
            entity.Property(e => e.WithholdFwt)
                .HasMaxLength(1)
                .HasColumnName("WITHHOLD_FWT");
        });

        modelBuilder.Entity<PsEmailAddressesV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_EMAIL_ADDRESSES_V");

            entity.HasIndex(e => new { e.Emplid, e.EAddrType }, "ucpathods_ps_email_emplid_type");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EAddrType)
                .HasMaxLength(4)
                .HasColumnName("E_ADDR_TYPE");
            entity.Property(e => e.EmailAddr)
                .HasMaxLength(70)
                .HasColumnName("EMAIL_ADDR");
            entity.Property(e => e.EmailSvmPrimaryEmail)
                .HasMaxLength(2)
                .HasColumnName("EMAIL__SVM_PRIMARY_EMAIL");
            entity.Property(e => e.EmailSvmSeqMrf).HasColumnName("EMAIL__SVM_SEQ_MRF");
            entity.Property(e => e.EmailSvmSeqNum).HasColumnName("EMAIL__SVM_SEQ_NUM");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PrefEmailFlag)
                .HasMaxLength(1)
                .HasColumnName("PREF_EMAIL_FLAG");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsEmplClassTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_EMPL_CLASS_TBL_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DataTypeCd)
                .HasMaxLength(1)
                .HasColumnName("DATA_TYPE_CD");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EmplClass)
                .HasMaxLength(3)
                .HasColumnName("EMPL_CLASS");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsErnProgramTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ERN_PROGRAM_TBL_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.ErnProgram)
                .HasMaxLength(3)
                .HasColumnName("ERN_PROGRAM");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsEthnicGrpTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_ETHNIC_GRP_TBL_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr50)
                .HasMaxLength(50)
                .HasColumnName("DESCR50");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EthnicCategory)
                .HasMaxLength(1)
                .HasColumnName("ETHNIC_CATEGORY");
            entity.Property(e => e.EthnicGroup)
                .HasMaxLength(1)
                .HasColumnName("ETHNIC_GROUP");
            entity.Property(e => e.EthnicGrpCd)
                .HasMaxLength(8)
                .HasColumnName("ETHNIC_GRP_CD");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsGpAbsEaStaV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_GP_ABS_EA_STA_V");

            entity.Property(e => e.AbsEntrySrc)
                .HasMaxLength(1)
                .HasColumnName("ABS_ENTRY_SRC");
            entity.Property(e => e.AbsenceReason)
                .HasMaxLength(3)
                .HasColumnName("ABSENCE_REASON");
            entity.Property(e => e.ActionDt).HasColumnName("ACTION_DT");
            entity.Property(e => e.BgnDt).HasColumnName("BGN_DT");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EligGrp)
                .HasMaxLength(10)
                .HasColumnName("ELIG_GRP");
            entity.Property(e => e.EmplidCurrAppr)
                .HasMaxLength(11)
                .HasColumnName("EMPLID_CURR_APPR");
            entity.Property(e => e.EndDt).HasColumnName("END_DT");
            entity.Property(e => e.HrWfAction)
                .HasMaxLength(3)
                .HasColumnName("HR_WF_ACTION");
            entity.Property(e => e.LastUpdtDt).HasColumnName("LAST_UPDT_DT");
            entity.Property(e => e.ManagerApprInd)
                .HasMaxLength(1)
                .HasColumnName("MANAGER_APPR_IND");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Oprid)
                .HasMaxLength(30)
                .HasColumnName("OPRID");
            entity.Property(e => e.PinTakeNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_TAKE_NUM");
            entity.Property(e => e.ReturnDt).HasColumnName("RETURN_DT");
            entity.Property(e => e.Seqnum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("SEQNUM");
            entity.Property(e => e.TransactionNbr)
                .HasColumnType("numeric(15, 0)")
                .HasColumnName("TRANSACTION_NBR");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.WfStatus)
                .HasMaxLength(1)
                .HasColumnName("WF_STATUS");
        });

        modelBuilder.Entity<PsGpAbsEaV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_GP_ABS_EA_V");

            entity.Property(e => e.AbsEntrySrc)
                .HasMaxLength(1)
                .HasColumnName("ABS_ENTRY_SRC");
            entity.Property(e => e.AbsenceReason)
                .HasMaxLength(3)
                .HasColumnName("ABSENCE_REASON");
            entity.Property(e => e.BgnDt).HasColumnName("BGN_DT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EndDt).HasColumnName("END_DT");
            entity.Property(e => e.LastUpdtDt).HasColumnName("LAST_UPDT_DT");
            entity.Property(e => e.ManagerApprInd)
                .HasMaxLength(1)
                .HasColumnName("MANAGER_APPR_IND");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PinTakeNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_TAKE_NUM");
            entity.Property(e => e.RequestDt).HasColumnName("REQUEST_DT");
            entity.Property(e => e.ReturnDt).HasColumnName("RETURN_DT");
            entity.Property(e => e.TransactionNbr)
                .HasColumnType("numeric(15, 0)")
                .HasColumnName("TRANSACTION_NBR");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.WfStatus)
                .HasMaxLength(1)
                .HasColumnName("WF_STATUS");
        });

        modelBuilder.Entity<PsGpAbsEventV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_GP_ABS_EVENT_V");

            entity.Property(e => e.AbsCanReason)
                .HasMaxLength(3)
                .HasColumnName("ABS_CAN_REASON");
            entity.Property(e => e.AbsEntrySrc)
                .HasMaxLength(1)
                .HasColumnName("ABS_ENTRY_SRC");
            entity.Property(e => e.AbsEvtFcstVal)
                .HasMaxLength(30)
                .HasColumnName("ABS_EVT_FCST_VAL");
            entity.Property(e => e.AbsenceReason)
                .HasMaxLength(3)
                .HasColumnName("ABSENCE_REASON");
            entity.Property(e => e.ActionDtSs).HasColumnName("ACTION_DT_SS");
            entity.Property(e => e.AllDaysInd)
                .HasMaxLength(1)
                .HasColumnName("ALL_DAYS_IND");
            entity.Property(e => e.BeginDayHalfInd)
                .HasMaxLength(1)
                .HasColumnName("BEGIN_DAY_HALF_IND");
            entity.Property(e => e.BeginDayHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("BEGIN_DAY_HRS");
            entity.Property(e => e.BgnDt).HasColumnName("BGN_DT");
            entity.Property(e => e.CalRunId)
                .HasMaxLength(18)
                .HasColumnName("CAL_RUN_ID");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.CurrencyCd1)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD1");
            entity.Property(e => e.CurrencyCd2)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD2");
            entity.Property(e => e.CurrencyCd3)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD3");
            entity.Property(e => e.CurrencyCd4)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD4");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.DurationAbs)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("DURATION_ABS");
            entity.Property(e => e.DurationDys)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("DURATION_DYS");
            entity.Property(e => e.DurationHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("DURATION_HOURS");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EndDayHalfInd)
                .HasMaxLength(1)
                .HasColumnName("END_DAY_HALF_IND");
            entity.Property(e => e.EndDayHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("END_DAY_HRS");
            entity.Property(e => e.EndDt).HasColumnName("END_DT");
            entity.Property(e => e.EndTime).HasColumnName("END_TIME");
            entity.Property(e => e.EndTime2).HasColumnName("END_TIME2");
            entity.Property(e => e.EvtConfig1)
                .HasMaxLength(10)
                .HasColumnName("EVT_CONFIG1");
            entity.Property(e => e.EvtConfig1Dec)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG1_DEC");
            entity.Property(e => e.EvtConfig1Dt).HasColumnName("EVT_CONFIG1_DT");
            entity.Property(e => e.EvtConfig1Mon)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG1_MON");
            entity.Property(e => e.EvtConfig2)
                .HasMaxLength(10)
                .HasColumnName("EVT_CONFIG2");
            entity.Property(e => e.EvtConfig2Dec)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG2_DEC");
            entity.Property(e => e.EvtConfig2Dt).HasColumnName("EVT_CONFIG2_DT");
            entity.Property(e => e.EvtConfig2Mon)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG2_MON");
            entity.Property(e => e.EvtConfig3)
                .HasMaxLength(10)
                .HasColumnName("EVT_CONFIG3");
            entity.Property(e => e.EvtConfig3Dec)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG3_DEC");
            entity.Property(e => e.EvtConfig3Dt).HasColumnName("EVT_CONFIG3_DT");
            entity.Property(e => e.EvtConfig3Mon)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG3_MON");
            entity.Property(e => e.EvtConfig4)
                .HasMaxLength(10)
                .HasColumnName("EVT_CONFIG4");
            entity.Property(e => e.EvtConfig4Dec)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG4_DEC");
            entity.Property(e => e.EvtConfig4Dt).HasColumnName("EVT_CONFIG4_DT");
            entity.Property(e => e.EvtConfig4Mon)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("EVT_CONFIG4_MON");
            entity.Property(e => e.FcstDttm).HasColumnName("FCST_DTTM");
            entity.Property(e => e.FirstProcDt).HasColumnName("FIRST_PROC_DT");
            entity.Property(e => e.LastUpdtDt).HasColumnName("LAST_UPDT_DT");
            entity.Property(e => e.ManagerApprInd)
                .HasMaxLength(1)
                .HasColumnName("MANAGER_APPR_IND");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OrigBeginDt).HasColumnName("ORIG_BEGIN_DT");
            entity.Property(e => e.OvrdAdjVal)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("OVRD_ADJ_VAL");
            entity.Property(e => e.OvrdEntVal)
                .HasColumnType("numeric(10, 6)")
                .HasColumnName("OVRD_ENT_VAL");
            entity.Property(e => e.PinTakeNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_TAKE_NUM");
            entity.Property(e => e.PrcEvtActnOptn)
                .HasMaxLength(1)
                .HasColumnName("PRC_EVT_ACTN_OPTN");
            entity.Property(e => e.ProcessDt).HasColumnName("PROCESS_DT");
            entity.Property(e => e.PyeRunNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PYE_RUN_NUM");
            entity.Property(e => e.StartTime).HasColumnName("START_TIME");
            entity.Property(e => e.StartTime2).HasColumnName("START_TIME2");
            entity.Property(e => e.TransactionNbr)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("TRANSACTION_NBR");
            entity.Property(e => e.TransactionNbrEa)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("TRANSACTION_NBR_EA");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.VoidedInd)
                .HasMaxLength(1)
                .HasColumnName("VOIDED_IND");
            entity.Property(e => e.WfStatus)
                .HasMaxLength(1)
                .HasColumnName("WF_STATUS");
        });

        modelBuilder.Entity<PsGpAbsReasonV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_GP_ABS_REASON_V");

            entity.Property(e => e.AbsTypeOptn)
                .HasMaxLength(3)
                .HasColumnName("ABS_TYPE_OPTN");
            entity.Property(e => e.AbsenceReason)
                .HasMaxLength(3)
                .HasColumnName("ABSENCE_REASON");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UsedBy)
                .HasMaxLength(1)
                .HasColumnName("USED_BY");
        });

        modelBuilder.Entity<PsGpPinV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_GP_PIN_V");

            entity.Property(e => e.AutoAssignedType)
                .HasMaxLength(2)
                .HasColumnName("AUTO_ASSIGNED_TYPE");
            entity.Property(e => e.CheckGenerInd)
                .HasMaxLength(1)
                .HasColumnName("CHECK_GENER_IND");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DefnAsofdtOptn)
                .HasMaxLength(1)
                .HasColumnName("DEFN_ASOFDT_OPTN");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EntryTypeUserF1)
                .HasMaxLength(3)
                .HasColumnName("ENTRY_TYPE_USER_F1");
            entity.Property(e => e.EntryTypeUserF2)
                .HasMaxLength(3)
                .HasColumnName("ENTRY_TYPE_USER_F2");
            entity.Property(e => e.EntryTypeUserF3)
                .HasMaxLength(3)
                .HasColumnName("ENTRY_TYPE_USER_F3");
            entity.Property(e => e.EntryTypeUserF4)
                .HasMaxLength(3)
                .HasColumnName("ENTRY_TYPE_USER_F4");
            entity.Property(e => e.EntryTypeUserF5)
                .HasMaxLength(3)
                .HasColumnName("ENTRY_TYPE_USER_F5");
            entity.Property(e => e.EntryTypeUserF6)
                .HasMaxLength(3)
                .HasColumnName("ENTRY_TYPE_USER_F6");
            entity.Property(e => e.FcstInd)
                .HasMaxLength(1)
                .HasColumnName("FCST_IND");
            entity.Property(e => e.FcstReqInd)
                .HasMaxLength(1)
                .HasColumnName("FCST_REQ_IND");
            entity.Property(e => e.FldFmt)
                .HasMaxLength(1)
                .HasColumnName("FLD_FMT");
            entity.Property(e => e.GpVersion)
                .HasMaxLength(18)
                .HasColumnName("GP_VERSION");
            entity.Property(e => e.LastUpdtDttm).HasColumnName("LAST_UPDT_DTTM");
            entity.Property(e => e.LastUpdtOprid)
                .HasMaxLength(30)
                .HasColumnName("LAST_UPDT_OPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OvrdIndCal)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_CAL");
            entity.Property(e => e.OvrdIndElem)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_ELEM");
            entity.Property(e => e.OvrdIndPg)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_PG");
            entity.Property(e => e.OvrdIndPi)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_PI");
            entity.Property(e => e.OvrdIndPye)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_PYE");
            entity.Property(e => e.OvrdIndPyent)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_PYENT");
            entity.Property(e => e.OvrdIndSovr)
                .HasMaxLength(1)
                .HasColumnName("OVRD_IND_SOVR");
            entity.Property(e => e.PinCategory)
                .HasMaxLength(4)
                .HasColumnName("PIN_CATEGORY");
            entity.Property(e => e.PinClass)
                .HasMaxLength(2)
                .HasColumnName("PIN_CLASS");
            entity.Property(e => e.PinCode)
                .HasMaxLength(22)
                .HasColumnName("PIN_CODE");
            entity.Property(e => e.PinCustom1)
                .HasMaxLength(20)
                .HasColumnName("PIN_CUSTOM1");
            entity.Property(e => e.PinCustom2)
                .HasMaxLength(20)
                .HasColumnName("PIN_CUSTOM2");
            entity.Property(e => e.PinCustom3)
                .HasMaxLength(20)
                .HasColumnName("PIN_CUSTOM3");
            entity.Property(e => e.PinCustom4)
                .HasMaxLength(20)
                .HasColumnName("PIN_CUSTOM4");
            entity.Property(e => e.PinCustom5)
                .HasMaxLength(20)
                .HasColumnName("PIN_CUSTOM5");
            entity.Property(e => e.PinDriverNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_DRIVER_NUM");
            entity.Property(e => e.PinIndustry)
                .HasMaxLength(4)
                .HasColumnName("PIN_INDUSTRY");
            entity.Property(e => e.PinNm)
                .HasMaxLength(18)
                .HasColumnName("PIN_NM");
            entity.Property(e => e.PinNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_NUM");
            entity.Property(e => e.PinOwner)
                .HasMaxLength(1)
                .HasColumnName("PIN_OWNER");
            entity.Property(e => e.PinParentNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_PARENT_NUM");
            entity.Property(e => e.PinType)
                .HasMaxLength(2)
                .HasColumnName("PIN_TYPE");
            entity.Property(e => e.PinUserFld1Num)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_USER_FLD1_NUM");
            entity.Property(e => e.PinUserFld2Num)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_USER_FLD2_NUM");
            entity.Property(e => e.PinUserFld3Num)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_USER_FLD3_NUM");
            entity.Property(e => e.PinUserFld4Num)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_USER_FLD4_NUM");
            entity.Property(e => e.PinUserFld5Num)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_USER_FLD5_NUM");
            entity.Property(e => e.PinUserFld6Num)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_USER_FLD6_NUM");
            entity.Property(e => e.RecalcInd)
                .HasMaxLength(1)
                .HasColumnName("RECALC_IND");
            entity.Property(e => e.RtoDeltaUfLvl)
                .HasMaxLength(1)
                .HasColumnName("RTO_DELTA_UF_LVL");
            entity.Property(e => e.StoreRslt)
                .HasMaxLength(1)
                .HasColumnName("STORE_RSLT");
            entity.Property(e => e.StoreRsltIfZero)
                .HasMaxLength(1)
                .HasColumnName("STORE_RSLT_IF_ZERO");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UsedBy)
                .HasMaxLength(1)
                .HasColumnName("USED_BY");
        });

        modelBuilder.Entity<PsGpRsltAcumV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_GP_RSLT_ACUM_V");

            entity.Property(e => e.AcmFromDt).HasColumnName("ACM_FROM_DT");
            entity.Property(e => e.AcmPrdOptn)
                .HasMaxLength(1)
                .HasColumnName("ACM_PRD_OPTN");
            entity.Property(e => e.AcmThruDt).HasColumnName("ACM_THRU_DT");
            entity.Property(e => e.AcmType)
                .HasMaxLength(1)
                .HasColumnName("ACM_TYPE");
            entity.Property(e => e.CalId)
                .HasMaxLength(18)
                .HasColumnName("CAL_ID");
            entity.Property(e => e.CalRunId)
                .HasMaxLength(18)
                .HasColumnName("CAL_RUN_ID");
            entity.Property(e => e.CalcRsltVal)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("CALC_RSLT_VAL");
            entity.Property(e => e.CalcVal)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("CALC_VAL");
            entity.Property(e => e.CalledInSegInd)
                .HasMaxLength(1)
                .HasColumnName("CALLED_IN_SEG_IND");
            entity.Property(e => e.CorrRtoInd)
                .HasMaxLength(1)
                .HasColumnName("CORR_RTO_IND");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.EmplRcdAcum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD_ACUM");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.GpPaygroup)
                .HasMaxLength(10)
                .HasColumnName("GP_PAYGROUP");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OrigCalRunId)
                .HasMaxLength(18)
                .HasColumnName("ORIG_CAL_RUN_ID");
            entity.Property(e => e.PinNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_NUM");
            entity.Property(e => e.PinParentNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_PARENT_NUM");
            entity.Property(e => e.RsltSegNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("RSLT_SEG_NUM");
            entity.Property(e => e.SeqNum8)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("SEQ_NUM8");
            entity.Property(e => e.SliceBgnDt).HasColumnName("SLICE_BGN_DT");
            entity.Property(e => e.SliceEndDt).HasColumnName("SLICE_END_DT");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UserAdjVal)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("USER_ADJ_VAL");
            entity.Property(e => e.UserKey1)
                .HasMaxLength(25)
                .HasColumnName("USER_KEY1");
            entity.Property(e => e.UserKey2)
                .HasMaxLength(25)
                .HasColumnName("USER_KEY2");
            entity.Property(e => e.UserKey3)
                .HasMaxLength(25)
                .HasColumnName("USER_KEY3");
            entity.Property(e => e.UserKey4)
                .HasMaxLength(25)
                .HasColumnName("USER_KEY4");
            entity.Property(e => e.UserKey5)
                .HasMaxLength(25)
                .HasColumnName("USER_KEY5");
            entity.Property(e => e.UserKey6)
                .HasMaxLength(25)
                .HasColumnName("USER_KEY6");
            entity.Property(e => e.ValidInSegInd)
                .HasMaxLength(1)
                .HasColumnName("VALID_IN_SEG_IND");
        });

        modelBuilder.Entity<PsJobV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_JOB_V");

            entity.HasIndex(e => e.DmlInd, "ucpathods_ps_job_dml_for_vw_personJobPosition");

            entity.HasIndex(e => e.EmplStatus, "ucpathods_ps_job_empl_status_for_vw_personJobPosition");

            entity.HasIndex(e => e.Emplid, "ucpathods_ps_job_emplid_for_vw_personJobPosition");

            entity.HasIndex(e => new { e.Emplid, e.EmplRcd, e.Effdt, e.Effseq }, "ucpathods_ps_job_v_key");

            entity.HasIndex(e => new { e.JobSvmIsMostrecent, e.JobSvmPrimaryIdx }, "ucpathods_ps_job_v_svm_flags");

            entity.HasIndex(e => e.Deptid, "ucpathods_ps_ps_job_v_deptid");

            entity.HasIndex(e => e.Jobcode, "ucpathods_ps_ps_job_v_jobcode");

            entity.Property(e => e.AbsenceSystemCd)
                .HasMaxLength(3)
                .HasColumnName("ABSENCE_SYSTEM_CD");
            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDt).HasColumnName("ACTION_DT");
            entity.Property(e => e.ActionReason)
                .HasMaxLength(3)
                .HasColumnName("ACTION_REASON");
            entity.Property(e => e.AnnlBenefBaseRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ANNL_BENEF_BASE_RT");
            entity.Property(e => e.AnnualRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ANNUAL_RT");
            entity.Property(e => e.AsgnEndDt).HasColumnName("ASGN_END_DT");
            entity.Property(e => e.AsgnStartDt).HasColumnName("ASGN_START_DT");
            entity.Property(e => e.AutoEndFlg)
                .HasMaxLength(1)
                .HasColumnName("AUTO_END_FLG");
            entity.Property(e => e.BargUnit)
                .HasMaxLength(4)
                .HasColumnName("BARG_UNIT");
            entity.Property(e => e.BasAction)
                .HasMaxLength(3)
                .HasColumnName("BAS_ACTION");
            entity.Property(e => e.BasGroupId)
                .HasMaxLength(3)
                .HasColumnName("BAS_GROUP_ID");
            entity.Property(e => e.BenStatus)
                .HasMaxLength(4)
                .HasColumnName("BEN_STATUS");
            entity.Property(e => e.BenefitSystem)
                .HasMaxLength(2)
                .HasColumnName("BENEFIT_SYSTEM");
            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.ChangeAmt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("CHANGE_AMT");
            entity.Property(e => e.ChangePct)
                .HasColumnType("numeric(6, 3)")
                .HasColumnName("CHANGE_PCT");
            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.CobraAction)
                .HasMaxLength(3)
                .HasColumnName("COBRA_ACTION");
            entity.Property(e => e.CompFrequency)
                .HasMaxLength(5)
                .HasColumnName("COMP_FREQUENCY");
            entity.Property(e => e.Company)
                .HasMaxLength(3)
                .HasColumnName("COMPANY");
            entity.Property(e => e.Comprate)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("COMPRATE");
            entity.Property(e => e.ContractNum)
                .HasMaxLength(25)
                .HasColumnName("CONTRACT_NUM");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.CurRtType)
                .HasMaxLength(5)
                .HasColumnName("CUR_RT_TYPE");
            entity.Property(e => e.CurrencyCd)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD");
            entity.Property(e => e.DailyRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("DAILY_RT");
            entity.Property(e => e.DeptEntryDt).HasColumnName("DEPT_ENTRY_DT");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DirectlyTipped)
                .HasMaxLength(1)
                .HasColumnName("DIRECTLY_TIPPED");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EarnsDistType)
                .HasMaxLength(1)
                .HasColumnName("EARNS_DIST_TYPE");
            entity.Property(e => e.EeoClass)
                .HasMaxLength(1)
                .HasColumnName("EEO_CLASS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Effseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EFFSEQ");
            entity.Property(e => e.EligConfig1)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG1");
            entity.Property(e => e.EligConfig2)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG2");
            entity.Property(e => e.EligConfig3)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG3");
            entity.Property(e => e.EligConfig4)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG4");
            entity.Property(e => e.EligConfig5)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG5");
            entity.Property(e => e.EligConfig6)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG6");
            entity.Property(e => e.EligConfig7)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG7");
            entity.Property(e => e.EligConfig8)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG8");
            entity.Property(e => e.EligConfig9)
                .HasMaxLength(10)
                .HasColumnName("ELIG_CONFIG9");
            entity.Property(e => e.EmplClass)
                .HasMaxLength(3)
                .HasColumnName("EMPL_CLASS");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.EmplStatus)
                .HasMaxLength(1)
                .HasColumnName("EMPL_STATUS");
            entity.Property(e => e.EmplType)
                .HasMaxLength(1)
                .HasColumnName("EMPL_TYPE");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EncumbOverride)
                .HasMaxLength(1)
                .HasColumnName("ENCUMB_OVERRIDE");
            entity.Property(e => e.Estabid)
                .HasMaxLength(12)
                .HasColumnName("ESTABID");
            entity.Property(e => e.ExpectedEndDate).HasColumnName("EXPECTED_END_DATE");
            entity.Property(e => e.ExpectedReturnDt).HasColumnName("EXPECTED_RETURN_DT");
            entity.Property(e => e.FicaStatusEe)
                .HasMaxLength(1)
                .HasColumnName("FICA_STATUS_EE");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.Fte)
                .HasColumnType("numeric(7, 6)")
                .HasColumnName("FTE");
            entity.Property(e => e.FullPartTime)
                .HasMaxLength(1)
                .HasColumnName("FULL_PART_TIME");
            entity.Property(e => e.GpAsofDtExgRt)
                .HasMaxLength(1)
                .HasColumnName("GP_ASOF_DT_EXG_RT");
            entity.Property(e => e.GpDfltCurrttyp)
                .HasMaxLength(1)
                .HasColumnName("GP_DFLT_CURRTTYP");
            entity.Property(e => e.GpDfltEligGrp)
                .HasMaxLength(1)
                .HasColumnName("GP_DFLT_ELIG_GRP");
            entity.Property(e => e.GpDfltExrtdt)
                .HasMaxLength(1)
                .HasColumnName("GP_DFLT_EXRTDT");
            entity.Property(e => e.GpEligGrp)
                .HasMaxLength(10)
                .HasColumnName("GP_ELIG_GRP");
            entity.Property(e => e.GpPaygroup)
                .HasMaxLength(10)
                .HasColumnName("GP_PAYGROUP");
            entity.Property(e => e.Grade)
                .HasMaxLength(3)
                .HasColumnName("GRADE");
            entity.Property(e => e.GradeEntryDt).HasColumnName("GRADE_ENTRY_DT");
            entity.Property(e => e.HireDt).HasColumnName("HIRE_DT");
            entity.Property(e => e.HolidaySchedule)
                .HasMaxLength(6)
                .HasColumnName("HOLIDAY_SCHEDULE");
            entity.Property(e => e.HourlyRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("HOURLY_RT");
            entity.Property(e => e.HrStatus)
                .HasMaxLength(1)
                .HasColumnName("HR_STATUS");
            entity.Property(e => e.JobDataSrcCd)
                .HasMaxLength(3)
                .HasColumnName("JOB_DATA_SRC_CD");
            entity.Property(e => e.JobEntryDt).HasColumnName("JOB_ENTRY_DT");
            entity.Property(e => e.JobIndicator)
                .HasMaxLength(1)
                .HasColumnName("JOB_INDICATOR");
            entity.Property(e => e.JobSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("JOB__SVM_IS_MOSTRECENT");
            entity.Property(e => e.JobSvmManualSep)
                .HasMaxLength(2)
                .HasColumnName("JOB__SVM_MANUAL_SEP");
            entity.Property(e => e.JobSvmPrimaryIdx)
                .HasMaxLength(2)
                .HasColumnName("JOB__SVM_PRIMARY_IDX");
            entity.Property(e => e.JobSvmSeqMrf).HasColumnName("JOB__SVM_SEQ_MRF");
            entity.Property(e => e.JobSvmSeqNum).HasColumnName("JOB__SVM_SEQ_NUM");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.LastDateWorked).HasColumnName("LAST_DATE_WORKED");
            entity.Property(e => e.LastHireDt).HasColumnName("LAST_HIRE_DT");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.LdwOvr)
                .HasMaxLength(1)
                .HasColumnName("LDW_OVR");
            entity.Property(e => e.Location)
                .HasMaxLength(10)
                .HasColumnName("LOCATION");
            entity.Property(e => e.LstAsgnStartDt).HasColumnName("LST_ASGN_START_DT");
            entity.Property(e => e.LumpSumPay)
                .HasMaxLength(1)
                .HasColumnName("LUMP_SUM_PAY");
            entity.Property(e => e.MonthlyRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("MONTHLY_RT");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OfficerCd)
                .HasMaxLength(1)
                .HasColumnName("OFFICER_CD");
            entity.Property(e => e.PaySystemFlg)
                .HasMaxLength(2)
                .HasColumnName("PAY_SYSTEM_FLG");
            entity.Property(e => e.Paygroup)
                .HasMaxLength(3)
                .HasColumnName("PAYGROUP");
            entity.Property(e => e.PerOrg)
                .HasMaxLength(3)
                .HasColumnName("PER_ORG");
            entity.Property(e => e.PoiType)
                .HasMaxLength(5)
                .HasColumnName("POI_TYPE");
            entity.Property(e => e.PositionEntryDt).HasColumnName("POSITION_ENTRY_DT");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PositionOverride)
                .HasMaxLength(1)
                .HasColumnName("POSITION_OVERRIDE");
            entity.Property(e => e.PosnChangeRecord)
                .HasMaxLength(1)
                .HasColumnName("POSN_CHANGE_RECORD");
            entity.Property(e => e.ProrateCntAmt)
                .HasMaxLength(1)
                .HasColumnName("PRORATE_CNT_AMT");
            entity.Property(e => e.RegRegion)
                .HasMaxLength(5)
                .HasColumnName("REG_REGION");
            entity.Property(e => e.RegTemp)
                .HasMaxLength(1)
                .HasColumnName("REG_TEMP");
            entity.Property(e => e.ReportsTo)
                .HasMaxLength(8)
                .HasColumnName("REPORTS_TO");
            entity.Property(e => e.SalAdminPlan)
                .HasMaxLength(4)
                .HasColumnName("SAL_ADMIN_PLAN");
            entity.Property(e => e.SetidDept)
                .HasMaxLength(5)
                .HasColumnName("SETID_DEPT");
            entity.Property(e => e.SetidEmplClass)
                .HasMaxLength(5)
                .HasColumnName("SETID_EMPL_CLASS");
            entity.Property(e => e.SetidJobcode)
                .HasMaxLength(5)
                .HasColumnName("SETID_JOBCODE");
            entity.Property(e => e.SetidLocation)
                .HasMaxLength(5)
                .HasColumnName("SETID_LOCATION");
            entity.Property(e => e.SetidSalary)
                .HasMaxLength(5)
                .HasColumnName("SETID_SALARY");
            entity.Property(e => e.SetidSupvLvl)
                .HasMaxLength(5)
                .HasColumnName("SETID_SUPV_LVL");
            entity.Property(e => e.Shift)
                .HasMaxLength(1)
                .HasColumnName("SHIFT");
            entity.Property(e => e.ShiftFactor)
                .HasColumnType("numeric(4, 3)")
                .HasColumnName("SHIFT_FACTOR");
            entity.Property(e => e.ShiftRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("SHIFT_RT");
            entity.Property(e => e.StdHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("STD_HOURS");
            entity.Property(e => e.StdHrsFrequency)
                .HasMaxLength(5)
                .HasColumnName("STD_HRS_FREQUENCY");
            entity.Property(e => e.Step)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("STEP");
            entity.Property(e => e.StepEntryDt).HasColumnName("STEP_ENTRY_DT");
            entity.Property(e => e.SupervisorId)
                .HasMaxLength(11)
                .HasColumnName("SUPERVISOR_ID");
            entity.Property(e => e.SupvLvlId)
                .HasMaxLength(8)
                .HasColumnName("SUPV_LVL_ID");
            entity.Property(e => e.TaxLocationCd)
                .HasMaxLength(10)
                .HasColumnName("TAX_LOCATION_CD");
            entity.Property(e => e.TerminationDt).HasColumnName("TERMINATION_DT");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
            entity.Property(e => e.UnionSeniorityDt).HasColumnName("UNION_SENIORITY_DT");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.WorkDayHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("WORK_DAY_HOURS");
        });

        modelBuilder.Entity<PsJobcodeTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_JOBCODE_TBL_V");

            entity.HasIndex(e => e.Jobcode, "ucpathods_ps_jobcode_tbl_for_vw_jobCodeAndGroup");

            entity.Property(e => e.AvailTelework)
                .HasMaxLength(1)
                .HasColumnName("AVAIL_TELEWORK");
            entity.Property(e => e.BargUnit)
                .HasMaxLength(4)
                .HasColumnName("BARG_UNIT");
            entity.Property(e => e.CanNocCd)
                .HasMaxLength(10)
                .HasColumnName("CAN_NOC_CD");
            entity.Property(e => e.CompFrequency)
                .HasMaxLength(5)
                .HasColumnName("COMP_FREQUENCY");
            entity.Property(e => e.Company)
                .HasMaxLength(3)
                .HasColumnName("COMPANY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.CurrencyCd)
                .HasMaxLength(3)
                .HasColumnName("CURRENCY_CD");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DirectlyTipped)
                .HasMaxLength(1)
                .HasColumnName("DIRECTLY_TIPPED");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Eeo1code)
                .HasMaxLength(1)
                .HasColumnName("EEO1CODE");
            entity.Property(e => e.Eeo4code)
                .HasMaxLength(1)
                .HasColumnName("EEO4CODE");
            entity.Property(e => e.Eeo5code)
                .HasMaxLength(2)
                .HasColumnName("EEO5CODE");
            entity.Property(e => e.Eeo6code)
                .HasMaxLength(1)
                .HasColumnName("EEO6CODE");
            entity.Property(e => e.EeoJobGroup)
                .HasMaxLength(4)
                .HasColumnName("EEO_JOB_GROUP");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EgAcademicRank)
                .HasMaxLength(3)
                .HasColumnName("EG_ACADEMIC_RANK");
            entity.Property(e => e.EgGroup)
                .HasMaxLength(6)
                .HasColumnName("EG_GROUP");
            entity.Property(e => e.EncumbSalAmt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ENCUMB_SAL_AMT");
            entity.Property(e => e.EncumbSalOptn)
                .HasMaxLength(3)
                .HasColumnName("ENCUMB_SAL_OPTN");
            entity.Property(e => e.EncumberIndc)
                .HasMaxLength(1)
                .HasColumnName("ENCUMBER_INDC");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.FunctionCd)
                .HasMaxLength(2)
                .HasColumnName("FUNCTION_CD");
            entity.Property(e => e.Grade)
                .HasMaxLength(3)
                .HasColumnName("GRADE");
            entity.Property(e => e.Ipedsscode)
                .HasMaxLength(1)
                .HasColumnName("IPEDSSCODE");
            entity.Property(e => e.JobFamily)
                .HasMaxLength(6)
                .HasColumnName("JOB_FAMILY");
            entity.Property(e => e.JobFunction)
                .HasMaxLength(3)
                .HasColumnName("JOB_FUNCTION");
            entity.Property(e => e.JobSubFunc)
                .HasMaxLength(3)
                .HasColumnName("JOB_SUB_FUNC");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.JobcodeSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("JOBCODE__SVM_IS_MOSTRECENT");
            entity.Property(e => e.JobcodeSvmSeqMrf).HasColumnName("JOBCODE__SVM_SEQ_MRF");
            entity.Property(e => e.JobcodeSvmSeqNum).HasColumnName("JOBCODE__SVM_SEQ_NUM");
            entity.Property(e => e.KeyJobcode)
                .HasMaxLength(1)
                .HasColumnName("KEY_JOBCODE");
            entity.Property(e => e.LastUpdateDate).HasColumnName("LAST_UPDATE_DATE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.ManagerLevel)
                .HasMaxLength(2)
                .HasColumnName("MANAGER_LEVEL");
            entity.Property(e => e.MedChkupReq)
                .HasMaxLength(1)
                .HasColumnName("MED_CHKUP_REQ");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PosnMgmtIndc)
                .HasMaxLength(1)
                .HasColumnName("POSN_MGMT_INDC");
            entity.Property(e => e.RegRegion)
                .HasMaxLength(5)
                .HasColumnName("REG_REGION");
            entity.Property(e => e.RegTemp)
                .HasMaxLength(1)
                .HasColumnName("REG_TEMP");
            entity.Property(e => e.RetroPercent)
                .HasColumnType("numeric(6, 4)")
                .HasColumnName("RETRO_PERCENT");
            entity.Property(e => e.RetroRate)
                .HasColumnType("numeric(6, 4)")
                .HasColumnName("RETRO_RATE");
            entity.Property(e => e.SalAdminPlan)
                .HasMaxLength(4)
                .HasColumnName("SAL_ADMIN_PLAN");
            entity.Property(e => e.SalRangeCurrency)
                .HasMaxLength(3)
                .HasColumnName("SAL_RANGE_CURRENCY");
            entity.Property(e => e.SalRangeFreq)
                .HasMaxLength(5)
                .HasColumnName("SAL_RANGE_FREQ");
            entity.Property(e => e.SalRangeMaxRate)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("SAL_RANGE_MAX_RATE");
            entity.Property(e => e.SalRangeMidRate)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("SAL_RANGE_MID_RATE");
            entity.Property(e => e.SalRangeMinRate)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("SAL_RANGE_MIN_RATE");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.SetidSalary)
                .HasMaxLength(5)
                .HasColumnName("SETID_SALARY");
            entity.Property(e => e.StdHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("STD_HOURS");
            entity.Property(e => e.StdHrsFrequency)
                .HasMaxLength(5)
                .HasColumnName("STD_HRS_FREQUENCY");
            entity.Property(e => e.Step)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("STEP");
            entity.Property(e => e.SurveyJobCode)
                .HasMaxLength(8)
                .HasColumnName("SURVEY_JOB_CODE");
            entity.Property(e => e.SurveySalary)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("SURVEY_SALARY");
            entity.Property(e => e.TrnProgram)
                .HasMaxLength(6)
                .HasColumnName("TRN_PROGRAM");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UsOccCd)
                .HasMaxLength(4)
                .HasColumnName("US_OCC_CD");
            entity.Property(e => e.UsSocCd)
                .HasMaxLength(10)
                .HasColumnName("US_SOC_CD");
            entity.Property(e => e.WorkersCompCd)
                .HasMaxLength(4)
                .HasColumnName("WORKERS_COMP_CD");
        });

        modelBuilder.Entity<PsJpmCatItemsV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_JPM_CAT_ITEMS_V");

            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.CmCategory)
                .HasMaxLength(1)
                .HasColumnName("CM_CATEGORY");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EducationLvl)
                .HasMaxLength(2)
                .HasColumnName("EDUCATION_LVL");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EpSubLevel)
                .HasMaxLength(1)
                .HasColumnName("EP_SUB_LEVEL");
            entity.Property(e => e.FpDegreeLvl)
                .HasMaxLength(1)
                .HasColumnName("FP_DEGREE_LVL");
            entity.Property(e => e.HpStatsDegLvl)
                .HasMaxLength(2)
                .HasColumnName("HP_STATS_DEG_LVL");
            entity.Property(e => e.JpmCatItemId)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_ITEM_ID");
            entity.Property(e => e.JpmCatItemSrc)
                .HasMaxLength(4)
                .HasColumnName("JPM_CAT_ITEM_SRC");
            entity.Property(e => e.JpmCatType)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_TYPE");
            entity.Property(e => e.JpmDate1).HasColumnName("JPM_DATE_1");
            entity.Property(e => e.JpmDate2).HasColumnName("JPM_DATE_2");
            entity.Property(e => e.JpmDescr90)
                .HasMaxLength(90)
                .HasColumnName("JPM_DESCR90");
            entity.Property(e => e.JpmDuration1)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JPM_DURATION_1");
            entity.Property(e => e.JpmDuration2)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JPM_DURATION_2");
            entity.Property(e => e.JpmDurationType1)
                .HasMaxLength(1)
                .HasColumnName("JPM_DURATION_TYPE1");
            entity.Property(e => e.JpmDurationType2)
                .HasMaxLength(1)
                .HasColumnName("JPM_DURATION_TYPE2");
            entity.Property(e => e.JpmEvalMthd)
                .HasMaxLength(4)
                .HasColumnName("JPM_EVAL_MTHD");
            entity.Property(e => e.JpmText13251)
                .HasMaxLength(1325)
                .HasColumnName("JPM_TEXT1325_1");
            entity.Property(e => e.JpmText13252)
                .HasMaxLength(1325)
                .HasColumnName("JPM_TEXT1325_2");
            entity.Property(e => e.JpmText2541)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_1");
            entity.Property(e => e.JpmText2542)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_2");
            entity.Property(e => e.JpmText2543)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_3");
            entity.Property(e => e.JpmText2544)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_4");
            entity.Property(e => e.JpmYn1)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_1");
            entity.Property(e => e.JpmYn2)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_2");
            entity.Property(e => e.JpmYn3)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_3");
            entity.Property(e => e.JpmYn4)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_4");
            entity.Property(e => e.JpmYn5)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_5");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.NvqLevel)
                .HasMaxLength(1)
                .HasColumnName("NVQ_LEVEL");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.RatingModel)
                .HasMaxLength(4)
                .HasColumnName("RATING_MODEL");
            entity.Property(e => e.SatisfactionMthd)
                .HasMaxLength(1)
                .HasColumnName("SATISFACTION_MTHD");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsJpmCatTypesV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_JPM_CAT_TYPES_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.JpmAdhocFlg)
                .HasMaxLength(1)
                .HasColumnName("JPM_ADHOC_FLG");
            entity.Property(e => e.JpmCatType)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_TYPE");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.SystemDataFlg)
                .HasMaxLength(1)
                .HasColumnName("SYSTEM_DATA_FLG");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsJpmJpItemsV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_JPM_JP_ITEMS_V");

            entity.Property(e => e.AverageGrade)
                .HasMaxLength(5)
                .HasColumnName("AVERAGE_GRADE");
            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EpAppraisalId)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EP_APPRAISAL_ID");
            entity.Property(e => e.EvaluationId)
                .HasMaxLength(2)
                .HasColumnName("EVALUATION_ID");
            entity.Property(e => e.FpDegrRequired)
                .HasMaxLength(1)
                .HasColumnName("FP_DEGR_REQUIRED");
            entity.Property(e => e.FpSkilHir)
                .HasMaxLength(1)
                .HasColumnName("FP_SKIL_HIR");
            entity.Property(e => e.FpSkilPrm)
                .HasMaxLength(1)
                .HasColumnName("FP_SKIL_PRM");
            entity.Property(e => e.FpSkilTen)
                .HasMaxLength(1)
                .HasColumnName("FP_SKIL_TEN");
            entity.Property(e => e.FpSubjectCd)
                .HasMaxLength(3)
                .HasColumnName("FP_SUBJECT_CD");
            entity.Property(e => e.IpeSw)
                .HasMaxLength(1)
                .HasColumnName("IPE_SW");
            entity.Property(e => e.JpmAdhocDescr)
                .HasMaxLength(80)
                .HasColumnName("JPM_ADHOC_DESCR");
            entity.Property(e => e.JpmAreaPref1)
                .HasMaxLength(2)
                .HasColumnName("JPM_AREA_PREF_1");
            entity.Property(e => e.JpmAreaPref2)
                .HasMaxLength(2)
                .HasColumnName("JPM_AREA_PREF_2");
            entity.Property(e => e.JpmAreaPref3)
                .HasMaxLength(2)
                .HasColumnName("JPM_AREA_PREF_3");
            entity.Property(e => e.JpmCatItemId)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_ITEM_ID");
            entity.Property(e => e.JpmCatItemQual)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_ITEM_QUAL");
            entity.Property(e => e.JpmCatItemQual2)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_ITEM_QUAL2");
            entity.Property(e => e.JpmCatType)
                .HasMaxLength(12)
                .HasColumnName("JPM_CAT_TYPE");
            entity.Property(e => e.JpmCntryPref1)
                .HasMaxLength(3)
                .HasColumnName("JPM_CNTRY_PREF_1");
            entity.Property(e => e.JpmCntryPref2)
                .HasMaxLength(3)
                .HasColumnName("JPM_CNTRY_PREF_2");
            entity.Property(e => e.JpmCntryPref3)
                .HasMaxLength(3)
                .HasColumnName("JPM_CNTRY_PREF_3");
            entity.Property(e => e.JpmDate1).HasColumnName("JPM_DATE_1");
            entity.Property(e => e.JpmDate2).HasColumnName("JPM_DATE_2");
            entity.Property(e => e.JpmDate3).HasColumnName("JPM_DATE_3");
            entity.Property(e => e.JpmDate4).HasColumnName("JPM_DATE_4");
            entity.Property(e => e.JpmDate5).HasColumnName("JPM_DATE_5");
            entity.Property(e => e.JpmDate6).HasColumnName("JPM_DATE_6");
            entity.Property(e => e.JpmDecimal1)
                .HasColumnType("numeric(9, 2)")
                .HasColumnName("JPM_DECIMAL_1");
            entity.Property(e => e.JpmDecimal2)
                .HasColumnType("numeric(9, 2)")
                .HasColumnName("JPM_DECIMAL_2");
            entity.Property(e => e.JpmEvalMthd)
                .HasMaxLength(4)
                .HasColumnName("JPM_EVAL_MTHD");
            entity.Property(e => e.JpmImportance)
                .HasMaxLength(1)
                .HasColumnName("JPM_IMPORTANCE");
            entity.Property(e => e.JpmInteger1)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JPM_INTEGER_1");
            entity.Property(e => e.JpmInteger2)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JPM_INTEGER_2");
            entity.Property(e => e.JpmInterestLevel)
                .HasMaxLength(1)
                .HasColumnName("JPM_INTEREST_LEVEL");
            entity.Property(e => e.JpmItemKeyId)
                .HasColumnType("numeric(12, 0)")
                .HasColumnName("JPM_ITEM_KEY_ID");
            entity.Property(e => e.JpmJpItemSrc)
                .HasMaxLength(4)
                .HasColumnName("JPM_JP_ITEM_SRC");
            entity.Property(e => e.JpmJpQualSet)
                .HasMaxLength(12)
                .HasColumnName("JPM_JP_QUAL_SET");
            entity.Property(e => e.JpmJpQualSet2)
                .HasMaxLength(12)
                .HasColumnName("JPM_JP_QUAL_SET2");
            entity.Property(e => e.JpmLocBunit1)
                .HasMaxLength(5)
                .HasColumnName("JPM_LOC_BUNIT_1");
            entity.Property(e => e.JpmLocBunit2)
                .HasMaxLength(5)
                .HasColumnName("JPM_LOC_BUNIT_2");
            entity.Property(e => e.JpmLocation1)
                .HasMaxLength(10)
                .HasColumnName("JPM_LOCATION_1");
            entity.Property(e => e.JpmLocation2)
                .HasMaxLength(10)
                .HasColumnName("JPM_LOCATION_2");
            entity.Property(e => e.JpmMandatory)
                .HasMaxLength(1)
                .HasColumnName("JPM_MANDATORY");
            entity.Property(e => e.JpmMinorCd)
                .HasMaxLength(10)
                .HasColumnName("JPM_MINOR_CD");
            entity.Property(e => e.JpmObstacle1)
                .HasMaxLength(2)
                .HasColumnName("JPM_OBSTACLE_1");
            entity.Property(e => e.JpmParentKeyId)
                .HasColumnType("numeric(12, 0)")
                .HasColumnName("JPM_PARENT_KEY_ID");
            entity.Property(e => e.JpmPct1)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JPM_PCT_1");
            entity.Property(e => e.JpmPct2)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JPM_PCT_2");
            entity.Property(e => e.JpmPersonId1)
                .HasMaxLength(11)
                .HasColumnName("JPM_PERSON_ID_1");
            entity.Property(e => e.JpmProfileId)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROFILE_ID");
            entity.Property(e => e.JpmPrompt1)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_1");
            entity.Property(e => e.JpmPrompt10)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_10");
            entity.Property(e => e.JpmPrompt11)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_11");
            entity.Property(e => e.JpmPrompt12)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_12");
            entity.Property(e => e.JpmPrompt13)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_13");
            entity.Property(e => e.JpmPrompt14)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_14");
            entity.Property(e => e.JpmPrompt15)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_15");
            entity.Property(e => e.JpmPrompt16)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_16");
            entity.Property(e => e.JpmPrompt17)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_17");
            entity.Property(e => e.JpmPrompt18)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_18");
            entity.Property(e => e.JpmPrompt19)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_19");
            entity.Property(e => e.JpmPrompt2)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_2");
            entity.Property(e => e.JpmPrompt20)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_20");
            entity.Property(e => e.JpmPrompt3)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_3");
            entity.Property(e => e.JpmPrompt4)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_4");
            entity.Property(e => e.JpmPrompt5)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_5");
            entity.Property(e => e.JpmPrompt6)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_6");
            entity.Property(e => e.JpmPrompt7)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_7");
            entity.Property(e => e.JpmPrompt8)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_8");
            entity.Property(e => e.JpmPrompt9)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROMPT_9");
            entity.Property(e => e.JpmRating1)
                .HasMaxLength(1)
                .HasColumnName("JPM_RATING1");
            entity.Property(e => e.JpmRating2)
                .HasMaxLength(1)
                .HasColumnName("JPM_RATING2");
            entity.Property(e => e.JpmRating3)
                .HasMaxLength(1)
                .HasColumnName("JPM_RATING3");
            entity.Property(e => e.JpmSetidLoc1)
                .HasMaxLength(5)
                .HasColumnName("JPM_SETID_LOC_1");
            entity.Property(e => e.JpmSetidLoc2)
                .HasMaxLength(5)
                .HasColumnName("JPM_SETID_LOC_2");
            entity.Property(e => e.JpmSourceId1)
                .HasMaxLength(12)
                .HasColumnName("JPM_SOURCE_ID1");
            entity.Property(e => e.JpmSourceId2)
                .HasMaxLength(12)
                .HasColumnName("JPM_SOURCE_ID2");
            entity.Property(e => e.JpmSourceId3)
                .HasMaxLength(12)
                .HasColumnName("JPM_SOURCE_ID3");
            entity.Property(e => e.JpmText13251)
                .HasMaxLength(1325)
                .HasColumnName("JPM_TEXT1325_1");
            entity.Property(e => e.JpmText13252)
                .HasMaxLength(1325)
                .HasColumnName("JPM_TEXT1325_2");
            entity.Property(e => e.JpmText2541)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_1");
            entity.Property(e => e.JpmText2542)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_2");
            entity.Property(e => e.JpmText2543)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_3");
            entity.Property(e => e.JpmText2544)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_4");
            entity.Property(e => e.JpmText2545)
                .HasMaxLength(254)
                .HasColumnName("JPM_TEXT254_5");
            entity.Property(e => e.JpmVerifyMethod)
                .HasMaxLength(1)
                .HasColumnName("JPM_VERIFY_METHOD");
            entity.Property(e => e.JpmWfStatus)
                .HasMaxLength(2)
                .HasColumnName("JPM_WF_STATUS");
            entity.Property(e => e.JpmYn1)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_1");
            entity.Property(e => e.JpmYn2)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_2");
            entity.Property(e => e.JpmYn3)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_3");
            entity.Property(e => e.JpmYn4)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_4");
            entity.Property(e => e.JpmYn5)
                .HasMaxLength(1)
                .HasColumnName("JPM_YN_5");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.Location)
                .HasMaxLength(10)
                .HasColumnName("LOCATION");
            entity.Property(e => e.MajorCode)
                .HasMaxLength(10)
                .HasColumnName("MAJOR_CODE");
            entity.Property(e => e.MajorDescr)
                .HasMaxLength(100)
                .HasColumnName("MAJOR_DESCR");
            entity.Property(e => e.MinorDescr)
                .HasMaxLength(100)
                .HasColumnName("MINOR_DESCR");
            entity.Property(e => e.NvqStatus)
                .HasMaxLength(1)
                .HasColumnName("NVQ_STATUS");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.RatingModel)
                .HasMaxLength(4)
                .HasColumnName("RATING_MODEL");
            entity.Property(e => e.SchoolCode)
                .HasMaxLength(10)
                .HasColumnName("SCHOOL_CODE");
            entity.Property(e => e.SchoolDescr)
                .HasMaxLength(100)
                .HasColumnName("SCHOOL_DESCR");
            entity.Property(e => e.SchoolType)
                .HasMaxLength(3)
                .HasColumnName("SCHOOL_TYPE");
            entity.Property(e => e.SetidDept)
                .HasMaxLength(5)
                .HasColumnName("SETID_DEPT");
            entity.Property(e => e.SetidLocation)
                .HasMaxLength(5)
                .HasColumnName("SETID_LOCATION");
            entity.Property(e => e.State)
                .HasMaxLength(6)
                .HasColumnName("STATE");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsJpmProfileV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_JPM_PROFILE_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.JpmJpPrflStatus)
                .HasMaxLength(1)
                .HasColumnName("JPM_JP_PRFL_STATUS");
            entity.Property(e => e.JpmJpType)
                .HasMaxLength(12)
                .HasColumnName("JPM_JP_TYPE");
            entity.Property(e => e.JpmLgcyPrflId)
                .HasMaxLength(12)
                .HasColumnName("JPM_LGCY_PRFL_ID");
            entity.Property(e => e.JpmOwnerEmplid)
                .HasMaxLength(11)
                .HasColumnName("JPM_OWNER_EMPLID");
            entity.Property(e => e.JpmProfileId)
                .HasMaxLength(12)
                .HasColumnName("JPM_PROFILE_ID");
            entity.Property(e => e.JpmProfileUsage)
                .HasMaxLength(1)
                .HasColumnName("JPM_PROFILE_USAGE");
            entity.Property(e => e.JpmSubscribe)
                .HasMaxLength(1)
                .HasColumnName("JPM_SUBSCRIBE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.StatusDt).HasColumnName("STATUS_DT");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsPerOrgInstV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_PER_ORG_INST_V");

            entity.HasIndex(e => e.Emplid, "ucpathods_ps_per_org_id_for_vwPerson");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.NeeProviderId)
                .HasMaxLength(10)
                .HasColumnName("NEE_PROVIDER_ID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OrgInstSrvDt).HasColumnName("ORG_INST_SRV_DT");
            entity.Property(e => e.OrgInstSrvOvr)
                .HasMaxLength(1)
                .HasColumnName("ORG_INST_SRV_OVR");
            entity.Property(e => e.OrgInstanceErn)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ORG_INSTANCE_ERN");
            entity.Property(e => e.OrigHireDt).HasColumnName("ORIG_HIRE_DT");
            entity.Property(e => e.OrigHireOvr)
                .HasMaxLength(1)
                .HasColumnName("ORIG_HIRE_OVR");
            entity.Property(e => e.PerOrg)
                .HasMaxLength(3)
                .HasColumnName("PER_ORG");
            entity.Property(e => e.PerorgSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PERORG__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PerorgSvmSeqMrf).HasColumnName("PERORG__SVM_SEQ_MRF");
            entity.Property(e => e.PerorgSvmSeqNum).HasColumnName("PERORG__SVM_SEQ_NUM");
            entity.Property(e => e.PoiType)
                .HasMaxLength(5)
                .HasColumnName("POI_TYPE");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsPersDataEffdtV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_PERS_DATA_EFFDT_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.FtStudent)
                .HasMaxLength(1)
                .HasColumnName("FT_STUDENT");
            entity.Property(e => e.HighestEducLvl)
                .HasMaxLength(2)
                .HasColumnName("HIGHEST_EDUC_LVL");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Pronoun)
                .HasMaxLength(2)
                .HasColumnName("PRONOUN");
            entity.Property(e => e.PsPersDataSvmDeptSeqNum).HasColumnName("PS_PERS_DATA__SVM_DEPT_SEQ_NUM");
            entity.Property(e => e.PsPersDataSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PS_PERS_DATA__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsPersDataSvmPrimary)
                .HasMaxLength(2)
                .HasColumnName("PS_PERS_DATA__SVM_PRIMARY");
            entity.Property(e => e.PsPersDataSvmSeqMrf).HasColumnName("PS_PERS_DATA__SVM_SEQ_MRF");
            entity.Property(e => e.PsPersDataSvmSeqNum).HasColumnName("PS_PERS_DATA__SVM_SEQ_NUM");
            entity.Property(e => e.RegRegion)
                .HasMaxLength(5)
                .HasColumnName("REG_REGION");
            entity.Property(e => e.Sex)
                .HasMaxLength(1)
                .HasColumnName("SEX");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsPersonV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_PERSON_V");

            entity.HasIndex(e => e.Emplid, "ucpathods_ps_person_emplid");

            entity.Property(e => e.Birthcountry)
                .HasMaxLength(3)
                .HasColumnName("BIRTHCOUNTRY");
            entity.Property(e => e.Birthdate).HasColumnName("BIRTHDATE");
            entity.Property(e => e.Birthplace)
                .HasMaxLength(30)
                .HasColumnName("BIRTHPLACE");
            entity.Property(e => e.Birthstate)
                .HasMaxLength(6)
                .HasColumnName("BIRTHSTATE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.DtOfDeath).HasColumnName("DT_OF_DEATH");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.LastChildUpddtm).HasColumnName("LAST_CHILD_UPDDTM");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PersonSvmPrimary)
                .HasMaxLength(2)
                .HasColumnName("PERSON__SVM_PRIMARY");
            entity.Property(e => e.PersonSvmSeqNum).HasColumnName("PERSON__SVM_SEQ_NUM");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsPersonalPhoneV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_PERSONAL_PHONE_V");

            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Extension)
                .HasMaxLength(6)
                .HasColumnName("EXTENSION");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Phone)
                .HasMaxLength(24)
                .HasColumnName("PHONE");
            entity.Property(e => e.PhoneType)
                .HasMaxLength(4)
                .HasColumnName("PHONE_TYPE");
            entity.Property(e => e.PrefPhoneFlag)
                .HasMaxLength(1)
                .HasColumnName("PREF_PHONE_FLAG");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsPositionDataV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_POSITION_DATA_V");

            entity.HasIndex(e => e.Deptid, "ucpathods_ps_position_data_v_deptid");

            entity.HasIndex(e => e.Jobcode, "ucpathods_ps_position_data_v_jobcode");

            entity.HasIndex(e => new { e.PositionNbr, e.Effdt }, "ucpathods_ps_position_data_v_key");

            entity.HasIndex(e => e.PosSvmIsMostrecent, "ucpathods_ps_position_data_v_svm_flags");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDt).HasColumnName("ACTION_DT");
            entity.Property(e => e.ActionReason)
                .HasMaxLength(3)
                .HasColumnName("ACTION_REASON");
            entity.Property(e => e.AddsToFteActual)
                .HasMaxLength(1)
                .HasColumnName("ADDS_TO_FTE_ACTUAL");
            entity.Property(e => e.AvailTeleworkPos)
                .HasMaxLength(1)
                .HasColumnName("AVAIL_TELEWORK_POS");
            entity.Property(e => e.BargUnit)
                .HasMaxLength(4)
                .HasColumnName("BARG_UNIT");
            entity.Property(e => e.BudgetedPosn)
                .HasMaxLength(1)
                .HasColumnName("BUDGETED_POSN");
            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.Company)
                .HasMaxLength(3)
                .HasColumnName("COMPANY");
            entity.Property(e => e.ConfidentialPosn)
                .HasMaxLength(1)
                .HasColumnName("CONFIDENTIAL_POSN");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EgAcademicRank)
                .HasMaxLength(3)
                .HasColumnName("EG_ACADEMIC_RANK");
            entity.Property(e => e.EgGroup)
                .HasMaxLength(6)
                .HasColumnName("EG_GROUP");
            entity.Property(e => e.EncumbSalAmt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ENCUMB_SAL_AMT");
            entity.Property(e => e.EncumbSalOptn)
                .HasMaxLength(3)
                .HasColumnName("ENCUMB_SAL_OPTN");
            entity.Property(e => e.EncumberIndc)
                .HasMaxLength(1)
                .HasColumnName("ENCUMBER_INDC");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.FriHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("FRI_HRS");
            entity.Property(e => e.Fte)
                .HasColumnType("numeric(7, 6)")
                .HasColumnName("FTE");
            entity.Property(e => e.FullPartTime)
                .HasMaxLength(1)
                .HasColumnName("FULL_PART_TIME");
            entity.Property(e => e.Grade)
                .HasMaxLength(3)
                .HasColumnName("GRADE");
            entity.Property(e => e.GvtCyberSecCd)
                .HasMaxLength(3)
                .HasColumnName("GVT_CYBER_SEC_CD");
            entity.Property(e => e.HealthCertificate)
                .HasMaxLength(1)
                .HasColumnName("HEALTH_CERTIFICATE");
            entity.Property(e => e.IncludeSalplnFlg)
                .HasMaxLength(1)
                .HasColumnName("INCLUDE_SALPLN_FLG");
            entity.Property(e => e.JobShare)
                .HasMaxLength(1)
                .HasColumnName("JOB_SHARE");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.KeyPosition)
                .HasMaxLength(1)
                .HasColumnName("KEY_POSITION");
            entity.Property(e => e.LanguageSkill)
                .HasMaxLength(2)
                .HasColumnName("LANGUAGE_SKILL");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.Location)
                .HasMaxLength(10)
                .HasColumnName("LOCATION");
            entity.Property(e => e.MailDrop)
                .HasMaxLength(50)
                .HasColumnName("MAIL_DROP");
            entity.Property(e => e.ManagerLevel)
                .HasMaxLength(2)
                .HasColumnName("MANAGER_LEVEL");
            entity.Property(e => e.MaxHeadCount)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("MAX_HEAD_COUNT");
            entity.Property(e => e.MonHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("MON_HRS");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Orgcode)
                .HasMaxLength(60)
                .HasColumnName("ORGCODE");
            entity.Property(e => e.OrgcodeFlag)
                .HasMaxLength(1)
                .HasColumnName("ORGCODE_FLAG");
            entity.Property(e => e.Phone)
                .HasMaxLength(24)
                .HasColumnName("PHONE");
            entity.Property(e => e.PosSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("POS__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PosSvmSeqMrf).HasColumnName("POS__SVM_SEQ_MRF");
            entity.Property(e => e.PosSvmSeqNum).HasColumnName("POS__SVM_SEQ_NUM");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PositionPoolId)
                .HasMaxLength(3)
                .HasColumnName("POSITION_POOL_ID");
            entity.Property(e => e.PosnStatus)
                .HasMaxLength(1)
                .HasColumnName("POSN_STATUS");
            entity.Property(e => e.RegRegion)
                .HasMaxLength(5)
                .HasColumnName("REG_REGION");
            entity.Property(e => e.RegTemp)
                .HasMaxLength(1)
                .HasColumnName("REG_TEMP");
            entity.Property(e => e.ReportDottedLine)
                .HasMaxLength(8)
                .HasColumnName("REPORT_DOTTED_LINE");
            entity.Property(e => e.ReportsTo)
                .HasMaxLength(8)
                .HasColumnName("REPORTS_TO");
            entity.Property(e => e.SalAdminPlan)
                .HasMaxLength(4)
                .HasColumnName("SAL_ADMIN_PLAN");
            entity.Property(e => e.SatHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("SAT_HRS");
            entity.Property(e => e.Seasonal)
                .HasMaxLength(1)
                .HasColumnName("SEASONAL");
            entity.Property(e => e.SecClearanceType)
                .HasMaxLength(3)
                .HasColumnName("SEC_CLEARANCE_TYPE");
            entity.Property(e => e.Shift)
                .HasMaxLength(1)
                .HasColumnName("SHIFT");
            entity.Property(e => e.SignAuthority)
                .HasMaxLength(1)
                .HasColumnName("SIGN_AUTHORITY");
            entity.Property(e => e.StatusDt).HasColumnName("STATUS_DT");
            entity.Property(e => e.StdHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("STD_HOURS");
            entity.Property(e => e.StdHrsFrequency)
                .HasMaxLength(5)
                .HasColumnName("STD_HRS_FREQUENCY");
            entity.Property(e => e.Step)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("STEP");
            entity.Property(e => e.SunHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("SUN_HRS");
            entity.Property(e => e.SupvLvlId)
                .HasMaxLength(8)
                .HasColumnName("SUPV_LVL_ID");
            entity.Property(e => e.ThursHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("THURS_HRS");
            entity.Property(e => e.TrnProgram)
                .HasMaxLength(6)
                .HasColumnName("TRN_PROGRAM");
            entity.Property(e => e.TuesHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("TUES_HRS");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.UpdateIncumbents)
                .HasMaxLength(1)
                .HasColumnName("UPDATE_INCUMBENTS");
            entity.Property(e => e.WedHrs)
                .HasColumnType("numeric(4, 2)")
                .HasColumnName("WED_HRS");
        });

        modelBuilder.Entity<PsPrimaryJobsV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_PRIMARY_JOBS_V");

            entity.HasIndex(e => new { e.Emplid, e.EmplRcd, e.Effdt }, "ucpathods_ps_primary_job_v_key");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.JobEffseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JOB_EFFSEQ");
            entity.Property(e => e.JobEmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("JOB_EMPL_RCD");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PriJobsSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PRI_JOBS__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PriJobsSvmSeqMrf).HasColumnName("PRI_JOBS__SVM_SEQ_MRF");
            entity.Property(e => e.PriJobsSvmSeqNum).HasColumnName("PRI_JOBS__SVM_SEQ_NUM");
            entity.Property(e => e.PrimaryFlag1)
                .HasMaxLength(1)
                .HasColumnName("PRIMARY_FLAG1");
            entity.Property(e => e.PrimaryFlag2)
                .HasMaxLength(1)
                .HasColumnName("PRIMARY_FLAG2");
            entity.Property(e => e.PrimaryJobApp)
                .HasMaxLength(2)
                .HasColumnName("PRIMARY_JOB_APP");
            entity.Property(e => e.PrimaryJobInd)
                .HasMaxLength(1)
                .HasColumnName("PRIMARY_JOB_IND");
            entity.Property(e => e.PrimaryJobsSrc)
                .HasMaxLength(1)
                .HasColumnName("PRIMARY_JOBS_SRC");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcAmSsRcdV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_AM_SS_RCD_V");

            entity.Property(e => e.Asofdate).HasColumnName("ASOFDATE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DescrDept)
                .HasMaxLength(30)
                .HasColumnName("DESCR_DEPT");
            entity.Property(e => e.DescrJobcode)
                .HasMaxLength(30)
                .HasColumnName("DESCR_JOBCODE");
            entity.Property(e => e.DescrPosition)
                .HasMaxLength(30)
                .HasColumnName("DESCR_POSITION");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EligGrp)
                .HasMaxLength(10)
                .HasColumnName("ELIG_GRP");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PayPeriodHrs)
                .HasColumnType("numeric(5, 2)")
                .HasColumnName("PAY_PERIOD_HRS");
            entity.Property(e => e.ServiceInd)
                .HasMaxLength(1)
                .HasColumnName("SERVICE_IND");
            entity.Property(e => e.UcAccrFactorP)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("UC_ACCR_FACTOR_P");
            entity.Property(e => e.UcAccrFactorS)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("UC_ACCR_FACTOR_S");
            entity.Property(e => e.UcAccrFactorV)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("UC_ACCR_FACTOR_V");
            entity.Property(e => e.UcPrdEarnedP)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("UC_PRD_EARNED_P");
            entity.Property(e => e.UcPrdEarnedS)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("UC_PRD_EARNED_S");
            entity.Property(e => e.UcPrdEarnedV)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("UC_PRD_EARNED_V");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcAmSsTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_AM_SS_TBL_V");

            entity.Property(e => e.Asofdate).HasColumnName("ASOFDATE");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.OrderNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ORDER_NUM");
            entity.Property(e => e.PinNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_NUM");
            entity.Property(e => e.UcAccrLimit)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_ACCR_LIMIT");
            entity.Property(e => e.UcAmSvmPrimary)
                .HasMaxLength(2)
                .HasColumnName("UC_AM__SVM_PRIMARY");
            entity.Property(e => e.UcAmSvmSeqNum).HasColumnName("UC_AM__SVM_SEQ_NUM");
            entity.Property(e => e.UcAprMaxInd)
                .HasMaxLength(1)
                .HasColumnName("UC_APR_MAX_IND");
            entity.Property(e => e.UcCurrBal)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_CURR_BAL");
            entity.Property(e => e.UcPrdAccrual)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_PRD_ACCRUAL");
            entity.Property(e => e.UcPrdAdjusted)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_PRD_ADJUSTED");
            entity.Property(e => e.UcPrdTaken)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_PRD_TAKEN");
            entity.Property(e => e.UcPrevBal)
                .HasColumnType("numeric(15, 2)")
                .HasColumnName("UC_PREV_BAL");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcCtoOscV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_CTO_OSC_V");

            entity.HasIndex(e => e.UcCtoOsCd, "ucpathods_ps_uc_cto_osc_key");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.CtoOscSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("CTO_OSC__SVM_IS_MOSTRECENT");
            entity.Property(e => e.CtoOscSvmSeqMrf).HasColumnName("CTO_OSC__SVM_SEQ_MRF");
            entity.Property(e => e.CtoOscSvmSeqNum).HasColumnName("CTO_OSC__SVM_SEQ_NUM");
            entity.Property(e => e.Descr50)
                .HasMaxLength(50)
                .HasColumnName("DESCR50");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UcCtoOsCd)
                .HasMaxLength(3)
                .HasColumnName("UC_CTO_OS_CD");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcExtSystemV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_EXT_SYSTEM_V");

            entity.HasIndex(e => new { e.Emplid, e.UcExtSystem, e.EffStatus }, "ucpathods_ext_system_key");

            entity.Property(e => e.BusinessUnit)
                .HasMaxLength(5)
                .HasColumnName("BUSINESS_UNIT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.ExtSystemSvmSeq).HasColumnName("EXT_SYSTEM__SVM_SEQ");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UcExtSystem)
                .HasMaxLength(50)
                .HasColumnName("UC_EXT_SYSTEM");
            entity.Property(e => e.UcExtSystemId)
                .HasMaxLength(254)
                .HasColumnName("UC_EXT_SYSTEM_ID");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcFundAttribV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_FUND_ATTRIB_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.FundCode)
                .HasMaxLength(5)
                .HasColumnName("FUND_CODE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.UcAttribute1)
                .HasMaxLength(1)
                .HasColumnName("UC_ATTRIBUTE1");
            entity.Property(e => e.UcAttribute2)
                .HasMaxLength(1)
                .HasColumnName("UC_ATTRIBUTE2");
            entity.Property(e => e.UcAttribute3)
                .HasMaxLength(1)
                .HasColumnName("UC_ATTRIBUTE3");
            entity.Property(e => e.UcAwardType)
                .HasMaxLength(1)
                .HasColumnName("UC_AWARD_TYPE");
            entity.Property(e => e.UcCaptype)
                .HasMaxLength(3)
                .HasColumnName("UC_CAPTYPE");
            entity.Property(e => e.UcEverify)
                .HasMaxLength(1)
                .HasColumnName("UC_EVERIFY");
            entity.Property(e => e.UcFedFlowThru)
                .HasMaxLength(1)
                .HasColumnName("UC_FED_FLOW_THRU");
            entity.Property(e => e.UcFederal)
                .HasMaxLength(1)
                .HasColumnName("UC_FEDERAL");
            entity.Property(e => e.UcFundEndDt).HasColumnName("UC_FUND_END_DT");
            entity.Property(e => e.UcFundTypeEncum)
                .HasMaxLength(1)
                .HasColumnName("UC_FUND_TYPE_ENCUM");
            entity.Property(e => e.UcGeneral)
                .HasMaxLength(1)
                .HasColumnName("UC_GENERAL");
            entity.Property(e => e.UcSponsorName)
                .HasMaxLength(25)
                .HasColumnName("UC_SPONSOR_NAME");
            entity.Property(e => e.UcSponsorTypeOt)
                .HasMaxLength(2)
                .HasColumnName("UC_SPONSOR_TYPE_OT");
            entity.Property(e => e.UcSponsored)
                .HasMaxLength(1)
                .HasColumnName("UC_SPONSORED");
            entity.Property(e => e.UcStateFund)
                .HasMaxLength(1)
                .HasColumnName("UC_STATE_FUND");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcGpAbsEaV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_GP_ABS_EA_V");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionReason)
                .HasMaxLength(3)
                .HasColumnName("ACTION_REASON");
            entity.Property(e => e.BgnDt).HasColumnName("BGN_DT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .HasColumnName("DML_IND");
            entity.Property(e => e.EmplClass)
                .HasMaxLength(3)
                .HasColumnName("EMPL_CLASS");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EndDt).HasColumnName("END_DT");
            entity.Property(e => e.GpAbsFmlaElig)
                .HasMaxLength(1)
                .HasColumnName("GP_ABS_FMLA_ELIG");
            entity.Property(e => e.GpAbsFmlaOvrrd)
                .HasMaxLength(1)
                .HasColumnName("GP_ABS_FMLA_OVRRD");
            entity.Property(e => e.LastDateWorked).HasColumnName("LAST_DATE_WORKED");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PayBeginDt).HasColumnName("PAY_BEGIN_DT");
            entity.Property(e => e.PayEndDt).HasColumnName("PAY_END_DT");
            entity.Property(e => e.PinTakeNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_TAKE_NUM");
            entity.Property(e => e.PinTkNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_TK_NUM");
            entity.Property(e => e.ReturnDt).HasColumnName("RETURN_DT");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.TransactionNbr)
                .HasColumnType("numeric(15, 0)")
                .HasColumnName("TRANSACTION_NBR");
            entity.Property(e => e.UcAbsAddlvCff)
                .HasMaxLength(1)
                .HasColumnName("UC_ABS_ADDLV_CFF");
            entity.Property(e => e.UcAbsAddlvEn1)
                .HasMaxLength(10)
                .HasColumnName("UC_ABS_ADDLV_EN1");
            entity.Property(e => e.UcAbsAddlvEn2)
                .HasMaxLength(10)
                .HasColumnName("UC_ABS_ADDLV_EN2");
            entity.Property(e => e.UcAbsAddlvEn3)
                .HasMaxLength(10)
                .HasColumnName("UC_ABS_ADDLV_EN3");
            entity.Property(e => e.UcAbsAddlvEn4)
                .HasMaxLength(10)
                .HasColumnName("UC_ABS_ADDLV_EN4");
            entity.Property(e => e.UcAbsAddlvEsl)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_ESL");
            entity.Property(e => e.UcAbsAddlvPc1)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_PC1");
            entity.Property(e => e.UcAbsAddlvPc2)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_PC2");
            entity.Property(e => e.UcAbsAddlvPc3)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_PC3");
            entity.Property(e => e.UcAbsAddlvPc4)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_PC4");
            entity.Property(e => e.UcAbsAddlvRgp)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_RGP");
            entity.Property(e => e.UcAbsAddlvSbp)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_SBP");
            entity.Property(e => e.UcAbsAddlvSll)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_SLL");
            entity.Property(e => e.UcAbsAddlvSls)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_SLS");
            entity.Property(e => e.UcAbsAddlvWcn)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_WCN");
            entity.Property(e => e.UcAbsAddlvWcp)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_WCP");
            entity.Property(e => e.UcAbsAddlvWcr)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_WCR");
            entity.Property(e => e.UcAbsAddlvWcs)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_ADDLV_WCS");
            entity.Property(e => e.UcAbsReason)
                .HasMaxLength(3)
                .HasColumnName("UC_ABS_REASON");
            entity.Property(e => e.UcAbsSabCrdt)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_ABS_SAB_CRDT");
            entity.Property(e => e.UcExcludeJob)
                .HasMaxLength(25)
                .HasColumnName("UC_EXCLUDE_JOB");
            entity.Property(e => e.UcFmlaAdjhrs)
                .HasColumnType("numeric(12, 2)")
                .HasColumnName("UC_FMLA_ADJHRS");
            entity.Property(e => e.UcGpAbsCfraElg)
                .HasMaxLength(1)
                .HasColumnName("UC_GP_ABS_CFRA_ELG");
            entity.Property(e => e.UcGpAbsCfraOvr)
                .HasMaxLength(1)
                .HasColumnName("UC_GP_ABS_CFRA_OVR");
            entity.Property(e => e.UcGpAbsPfcbOvr)
                .HasMaxLength(1)
                .HasColumnName("UC_GP_ABS_PFCB_OVR");
            entity.Property(e => e.UcPayReturnDt).HasColumnName("UC_PAY_RETURN_DT");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.WfStatus)
                .HasMaxLength(1)
                .HasColumnName("WF_STATUS");
        });

        modelBuilder.Entity<PsUcJobCodeTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_JOB_CODE_TBL_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Estabid)
                .HasMaxLength(12)
                .HasColumnName("ESTABID");
            entity.Property(e => e.JcgSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("JCG__SVM_IS_MOSTRECENT");
            entity.Property(e => e.JcgSvmSeqMrf).HasColumnName("JCG__SVM_SEQ_MRF");
            entity.Property(e => e.JcgSvmSeqNum).HasColumnName("JCG__SVM_SEQ_NUM");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UcJobGroup)
                .HasMaxLength(4)
                .HasColumnName("UC_JOB_GROUP");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcJobCodesV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_JOB_CODES_V");

            entity.HasIndex(e => e.Jobcode, "ucpathods_ps_uc_job_codes_for_vw_jobCodeAndGroup");

            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EmplClass)
                .HasMaxLength(3)
                .HasColumnName("EMPL_CLASS");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Setid)
                .HasMaxLength(5)
                .HasColumnName("SETID");
            entity.Property(e => e.UcAcaCompGrpCd)
                .HasMaxLength(3)
                .HasColumnName("UC_ACA_COMP_GRP_CD");
            entity.Property(e => e.UcBnExclElig)
                .HasMaxLength(1)
                .HasColumnName("UC_BN_EXCL_ELIG");
            entity.Property(e => e.UcBnHwElig)
                .HasMaxLength(1)
                .HasColumnName("UC_BN_HW_ELIG");
            entity.Property(e => e.UcByagrmnt)
                .HasMaxLength(1)
                .HasColumnName("UC_BYAGRMNT");
            entity.Property(e => e.UcCtoOsCd)
                .HasMaxLength(3)
                .HasColumnName("UC_CTO_OS_CD");
            entity.Property(e => e.UcEligibleOncall)
                .HasMaxLength(1)
                .HasColumnName("UC_ELIGIBLE_ONCALL");
            entity.Property(e => e.UcEligibleShiftd)
                .HasMaxLength(1)
                .HasColumnName("UC_ELIGIBLE_SHIFTD");
            entity.Property(e => e.UcFacultyIndc)
                .HasMaxLength(1)
                .HasColumnName("UC_FACULTY_INDC");
            entity.Property(e => e.UcOffscale)
                .HasMaxLength(1)
                .HasColumnName("UC_OFFSCALE");
            entity.Property(e => e.UcOshpdCode)
                .HasMaxLength(10)
                .HasColumnName("UC_OSHPD_CODE");
            entity.Property(e => e.UcRetmtSftyCd)
                .HasMaxLength(1)
                .HasColumnName("UC_RETMT_SFTY_CD");
            entity.Property(e => e.UcSummerSal)
                .HasMaxLength(1)
                .HasColumnName("UC_SUMMER_SAL");
            entity.Property(e => e.UcSyswdLcl)
                .HasMaxLength(1)
                .HasColumnName("UC_SYSWD_LCL");
            entity.Property(e => e.UcjobcodeSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("UCJOBCODE__SVM_IS_MOSTRECENT");
            entity.Property(e => e.UcjobcodeSvmSeqMrf).HasColumnName("UCJOBCODE__SVM_SEQ_MRF");
            entity.Property(e => e.UcjobcodeSvmSeqNum).HasColumnName("UCJOBCODE__SVM_SEQ_NUM");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcJobGrpDescV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_JOB_GRP_DESC_V");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Estabid)
                .HasMaxLength(12)
                .HasColumnName("ESTABID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UcJobGroup)
                .HasMaxLength(4)
                .HasColumnName("UC_JOB_GROUP");
            entity.Property(e => e.UcjobgroupSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("UCJOBGROUP__SVM_IS_MOSTRECENT");
            entity.Property(e => e.UcjobgroupSvmSeqMrf).HasColumnName("UCJOBGROUP__SVM_SEQ_MRF");
            entity.Property(e => e.UcjobgroupSvmSeqNum).HasColumnName("UCJOBGROUP__SVM_SEQ_NUM");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcSsDisclosurV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UC_SS_DISCLOSUR_V");

            entity.Property(e => e.ConfirmAccept)
                .HasMaxLength(1)
                .HasColumnName("CONFIRM_ACCEPT");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.UcAddrProc)
                .HasMaxLength(1)
                .HasColumnName("UC_ADDR_PROC");
            entity.Property(e => e.UcAddrRel)
                .HasMaxLength(1)
                .HasColumnName("UC_ADDR_REL");
            entity.Property(e => e.UcDisclosureStat)
                .HasMaxLength(1)
                .HasColumnName("UC_DISCLOSURE_STAT");
            entity.Property(e => e.UcEmailRel)
                .HasMaxLength(1)
                .HasColumnName("UC_EMAIL_REL");
            entity.Property(e => e.UcMobileRel)
                .HasMaxLength(1)
                .HasColumnName("UC_MOBILE_REL");
            entity.Property(e => e.UcPhoneProc)
                .HasMaxLength(1)
                .HasColumnName("UC_PHONE_PROC");
            entity.Property(e => e.UcPhoneRel)
                .HasMaxLength(1)
                .HasColumnName("UC_PHONE_REL");
            entity.Property(e => e.UcSpouseProc)
                .HasMaxLength(1)
                .HasColumnName("UC_SPOUSE_PROC");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
        });

        modelBuilder.Entity<PsUcdDmPsNamesPrefVnamesV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UCD_DM_PS_NAMES_PREF_VNAMES_V");

            entity.HasIndex(e => new { e.LastName, e.FirstName, e.Name }, "ucpathods_ps_ucd_dm_ps_names_pref_vnames_name");

            entity.Property(e => e.DwRecInsrtDttm).HasColumnName("DW_REC_INSRT_DTTM");
            entity.Property(e => e.DwRecInsrtId)
                .HasMaxLength(10)
                .IsFixedLength()
                .HasColumnName("DW_REC_INSRT_ID");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.FirstNameSrch)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME_SRCH");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.LastNameSrch)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME_SRCH");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(30)
                .HasColumnName("MIDDLE_NAME");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.NameDisplay)
                .HasMaxLength(60)
                .HasColumnName("NAME_DISPLAY");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
        });

        modelBuilder.Entity<PsUnionTblV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_UNION_TBL_V");

            entity.HasIndex(e => e.UnionCd, "ucpathods_ps_union_key");

            entity.Property(e => e.Address1)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS1");
            entity.Property(e => e.Address2)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS2");
            entity.Property(e => e.Address3)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS3");
            entity.Property(e => e.Address4)
                .HasMaxLength(55)
                .HasColumnName("ADDRESS4");
            entity.Property(e => e.BargUnit)
                .HasMaxLength(4)
                .HasColumnName("BARG_UNIT");
            entity.Property(e => e.CallbackMinHours)
                .HasColumnType("numeric(2, 1)")
                .HasColumnName("CALLBACK_MIN_HOURS");
            entity.Property(e => e.CallbackRate)
                .HasColumnType("numeric(2, 1)")
                .HasColumnName("CALLBACK_RATE");
            entity.Property(e => e.Certified)
                .HasMaxLength(1)
                .HasColumnName("CERTIFIED");
            entity.Property(e => e.City)
                .HasMaxLength(30)
                .HasColumnName("CITY");
            entity.Property(e => e.ClosedShop)
                .HasMaxLength(1)
                .HasColumnName("CLOSED_SHOP");
            entity.Property(e => e.ContactName)
                .HasMaxLength(50)
                .HasColumnName("CONTACT_NAME");
            entity.Property(e => e.ContractBeginDt).HasColumnName("CONTRACT_BEGIN_DT");
            entity.Property(e => e.ContractEndDt).HasColumnName("CONTRACT_END_DT");
            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.County)
                .HasMaxLength(30)
                .HasColumnName("COUNTY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Descrshort)
                .HasMaxLength(10)
                .HasColumnName("DESCRSHORT");
            entity.Property(e => e.DisabilityIns)
                .HasMaxLength(1)
                .HasColumnName("DISABILITY_INS");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.FicaPickup)
                .HasMaxLength(1)
                .HasColumnName("FICA_PICKUP");
            entity.Property(e => e.GeoCode)
                .HasMaxLength(11)
                .HasColumnName("GEO_CODE");
            entity.Property(e => e.HouseType)
                .HasMaxLength(2)
                .HasColumnName("HOUSE_TYPE");
            entity.Property(e => e.LifeIns)
                .HasMaxLength(2)
                .HasColumnName("LIFE_INS");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.Phone)
                .HasMaxLength(24)
                .HasColumnName("PHONE");
            entity.Property(e => e.Postal)
                .HasMaxLength(12)
                .HasColumnName("POSTAL");
            entity.Property(e => e.PsUnionSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PS_UNION__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsUnionSvmSeqMrf).HasColumnName("PS_UNION__SVM_SEQ_MRF");
            entity.Property(e => e.PsUnionSvmSeqNum).HasColumnName("PS_UNION__SVM_SEQ_NUM");
            entity.Property(e => e.RetmtPickupPct)
                .HasColumnType("numeric(3, 2)")
                .HasColumnName("RETMT_PICKUP_PCT");
            entity.Property(e => e.SdiAdminPct)
                .HasColumnType("numeric(2, 2)")
                .HasColumnName("SDI_ADMIN_PCT");
            entity.Property(e => e.SickPlan)
                .HasMaxLength(6)
                .HasColumnName("SICK_PLAN");
            entity.Property(e => e.State)
                .HasMaxLength(6)
                .HasColumnName("STATE");
            entity.Property(e => e.StdHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("STD_HOURS");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
            entity.Property(e => e.UnionLocalFlg)
                .HasMaxLength(1)
                .HasColumnName("UNION_LOCAL_FLG");
            entity.Property(e => e.UnionStewardName)
                .HasMaxLength(50)
                .HasColumnName("UNION_STEWARD_NAME");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.VacationPlan)
                .HasMaxLength(6)
                .HasColumnName("VACATION_PLAN");
            entity.Property(e => e.WorkDayHours)
                .HasColumnType("numeric(6, 2)")
                .HasColumnName("WORK_DAY_HOURS");
        });

        modelBuilder.Entity<PsVisaPmtDataV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PS_VISA_PMT_DATA_V");

            entity.Property(e => e.Country)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DependentId)
                .HasMaxLength(2)
                .HasColumnName("DEPENDENT_ID");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.DtIssued).HasColumnName("DT_ISSUED");
            entity.Property(e => e.DurationTime)
                .HasColumnType("numeric(5, 1)")
                .HasColumnName("DURATION_TIME");
            entity.Property(e => e.DurationType)
                .HasMaxLength(1)
                .HasColumnName("DURATION_TYPE");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EntryDt).HasColumnName("ENTRY_DT");
            entity.Property(e => e.ExpiratnDt).HasColumnName("EXPIRATN_DT");
            entity.Property(e => e.IssuingAuthority)
                .HasMaxLength(50)
                .HasColumnName("ISSUING_AUTHORITY");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PlaceIssued)
                .HasMaxLength(30)
                .HasColumnName("PLACE_ISSUED");
            entity.Property(e => e.StatusDt).HasColumnName("STATUS_DT");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.VisaPermitType)
                .HasMaxLength(3)
                .HasColumnName("VISA_PERMIT_TYPE");
            entity.Property(e => e.VisaWrkpmtNbr)
                .HasMaxLength(15)
                .HasColumnName("VISA_WRKPMT_NBR");
            entity.Property(e => e.VisaWrkpmtStatus)
                .HasMaxLength(1)
                .HasColumnName("VISA_WRKPMT_STATUS");
        });

        modelBuilder.Entity<PsxlatitemV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("PSXLATITEM_V");

            entity.HasIndex(e => new { e.Fieldname, e.EffStatus }, "ucpathods_psxlatitem_v_fieldname_and_status");

            entity.Property(e => e.CrBtDtm).HasColumnName("CR_BT_DTM");
            entity.Property(e => e.CrBtNbr).HasColumnName("CR_BT_NBR");
            entity.Property(e => e.DmlInd)
                .HasMaxLength(1)
                .IsFixedLength()
                .HasColumnName("DML_IND");
            entity.Property(e => e.EffStatus)
                .HasMaxLength(1)
                .HasColumnName("EFF_STATUS");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Fieldname)
                .HasMaxLength(18)
                .HasColumnName("FIELDNAME");
            entity.Property(e => e.Fieldvalue)
                .HasMaxLength(4)
                .HasColumnName("FIELDVALUE");
            entity.Property(e => e.Lastupddttm).HasColumnName("LASTUPDDTTM");
            entity.Property(e => e.Lastupdoprid)
                .HasMaxLength(30)
                .HasColumnName("LASTUPDOPRID");
            entity.Property(e => e.OdsVrsnNbr).HasColumnName("ODS_VRSN_NBR");
            entity.Property(e => e.PsxSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("PSX__SVM_IS_MOSTRECENT");
            entity.Property(e => e.PsxSvmSeqMrf).HasColumnName("PSX__SVM_SEQ_MRF");
            entity.Property(e => e.PsxSvmSeqNum).HasColumnName("PSX__SVM_SEQ_NUM");
            entity.Property(e => e.Syncid)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("SYNCID");
            entity.Property(e => e.UpdBtDtm).HasColumnName("UPD_BT_DTM");
            entity.Property(e => e.UpdBtNbr).HasColumnName("UPD_BT_NBR");
            entity.Property(e => e.Xlatlongname)
                .HasMaxLength(30)
                .HasColumnName("XLATLONGNAME");
            entity.Property(e => e.Xlatshortname)
                .HasMaxLength(10)
                .HasColumnName("XLATSHORTNAME");
        });

        modelBuilder.Entity<ServiceCredit>(entity =>
        {
            entity.HasKey(e => e.ServiceCreditRecordId);

            entity.ToTable("serviceCredit");

            entity.HasIndex(e => e.ServiceCreditMonthOffset, "attainedDate");

            entity.HasIndex(e => new { e.ServiceCreditHomeDept, e.ServiceCreditMonthOffset }, "dept_offset");

            entity.HasIndex(e => e.ServiceCreditHomeDept, "home_dept");

            entity.HasIndex(e => e.ServiceCreditRecordId, "recordID");

            entity.HasIndex(e => e.ServiceCreditSchoolId, "schoolID");

            entity.HasIndex(e => new { e.ServiceCreditSchoolId, e.ServiceCreditMonthOffset }, "school_offset");

            entity.Property(e => e.ServiceCreditRecordId).HasColumnName("serviceCredit_record_ID");
            entity.Property(e => e.ServiceCreditAccrualDate)
                .HasMaxLength(24)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_accrual_date");
            entity.Property(e => e.ServiceCreditCaoDisplayName)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_cao_display_name");
            entity.Property(e => e.ServiceCreditCaoMailId)
                .HasMaxLength(32)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_cao_mail_ID");
            entity.Property(e => e.ServiceCreditCaoMothraId)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_cao_mothra_ID");
            entity.Property(e => e.ServiceCreditCurrentAcrucode)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_current_acrucode");
            entity.Property(e => e.ServiceCreditDeptName)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_dept_name");
            entity.Property(e => e.ServiceCreditEmpName)
                .HasMaxLength(26)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_emp_name");
            entity.Property(e => e.ServiceCreditEmployeeId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_employee_ID");
            entity.Property(e => e.ServiceCreditHomeDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_home_dept");
            entity.Property(e => e.ServiceCreditLastRunDate)
                .HasColumnType("datetime")
                .HasColumnName("serviceCredit_last_run_date");
            entity.Property(e => e.ServiceCreditMonthOffset).HasColumnName("serviceCredit_month_offset");
            entity.Property(e => e.ServiceCreditNextAcrucode)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_next_acrucode");
            entity.Property(e => e.ServiceCreditOriginalHireDate)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_original_hire_date");
            entity.Property(e => e.ServiceCreditProgram)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_program");
            entity.Property(e => e.ServiceCreditSchoolId)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_school_ID");
            entity.Property(e => e.ServiceCreditServiceMonths).HasColumnName("serviceCredit_service_months");
            entity.Property(e => e.ServiceCreditServiceYears).HasColumnName("serviceCredit_service_years");
            entity.Property(e => e.ServiceCreditTitle)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("serviceCredit_title");
        });

        modelBuilder.Entity<ServiceCreditUnit>(entity =>
        {
            entity.ToTable("service_credit_units");

            entity.HasIndex(e => e.ServiceCreditDeptCode, "deptCode");

            entity.HasIndex(e => e.ServiceCreditCaoMailid, "mailID");

            entity.HasIndex(e => new { e.ServiceCreditCaoMailid, e.ServiceCreditDeptCode }, "maildID_deptCode");

            entity.Property(e => e.ServiceCreditUnitId).HasColumnName("service_credit_unit_ID");
            entity.Property(e => e.ServiceCreditCaoMailid)
                .HasMaxLength(32)
                .IsUnicode(false)
                .HasColumnName("service_credit_cao_mailid");
            entity.Property(e => e.ServiceCreditCaoMothraid)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("service_credit_cao_mothraid");
            entity.Property(e => e.ServiceCreditDeptCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("service_credit_dept_code");
            entity.Property(e => e.ServiceCreditDeptName)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("service_credit_dept_name");
        });

        modelBuilder.Entity<TitlecodeGroup>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("titlecode_group");

            entity.Property(e => e.Group)
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("group");
            entity.Property(e => e.Titlecode)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("titlecode");
        });

        modelBuilder.Entity<UcdEmployeeFlagsDOverride>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("UCD_EMPLOYEE_FLAGS_D_OVERRIDE");

            entity.Property(e => e.DdwMd5Type2)
                .HasMaxLength(32)
                .IsFixedLength()
                .HasColumnName("DDW_MD5_TYPE2");
            entity.Property(e => e.DwRecInsrtDttm).HasColumnName("DW_REC_INSRT_DTTM");
            entity.Property(e => e.DwRecInsrtId)
                .HasMaxLength(32)
                .HasColumnName("DW_REC_INSRT_ID");
            entity.Property(e => e.DwRecUpdtDttm).HasColumnName("DW_REC_UPDT_DTTM");
            entity.Property(e => e.DwRecUpdtId)
                .HasMaxLength(32)
                .HasColumnName("DW_REC_UPDT_ID");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FEDERATION_FLG");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FLG");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_SENATE_FLG");
            entity.Property(e => e.EmpAcdmcStdtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_STDT_FLG");
            entity.Property(e => e.EmpDKey)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMP_D_KEY");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_FACULTY_FLG");
            entity.Property(e => e.EmpFlgSvmIsMostrecent)
                .HasMaxLength(2)
                .HasColumnName("EMP_FLG__SVM_IS_MOSTRECENT");
            entity.Property(e => e.EmpFlgSvmSeqMrf).HasColumnName("EMP_FLG__SVM_SEQ_MRF");
            entity.Property(e => e.EmpFlgSvmSeqNum).HasColumnName("EMP_FLG__SVM_SEQ_NUM");
            entity.Property(e => e.EmpId)
                .HasMaxLength(11)
                .HasColumnName("EMP_ID");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_LADDER_RANK_FLG");
            entity.Property(e => e.EmpMgrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MGR_FLG");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_FLG");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CASUAL_FLG");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CNTRCT_FLG");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_FLG");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_SENIOR_MGMT_FLG");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_FLG");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_FLG");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_RESTRICTED_FLG");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CNTRCT_FLG");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLG");
            entity.Property(e => e.EmpSspFloaterFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLOATER_FLG");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_PER_DIEM_FLG");
            entity.Property(e => e.EmpSupvrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SUPVR_FLG");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_TEACHING_FACULTY_FLG");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_WOSEMP_FLG");
            entity.Property(e => e.SrcSysCd)
                .HasMaxLength(8)
                .HasColumnName("SRC_SYS_CD");
            entity.Property(e => e.SrcUpdtBtDttm).HasColumnName("SRC_UPDT_BT_DTTM");
        });

        modelBuilder.Entity<UcdFauDV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("UCD_FAU_D_V");

            entity.Property(e => e.Account)
                .HasMaxLength(7)
                .HasColumnName("ACCOUNT");
            entity.Property(e => e.AccountNm)
                .HasMaxLength(40)
                .HasColumnName("ACCOUNT_NM");
            entity.Property(e => e.Chart)
                .HasMaxLength(2)
                .HasColumnName("CHART");
            entity.Property(e => e.DwRecInsrtId)
                .HasMaxLength(20)
                .HasColumnName("DW_REC_INSRT_ID");
            entity.Property(e => e.DwRecInsrtTs).HasColumnName("DW_REC_INSRT_TS");
            entity.Property(e => e.FundCode)
                .HasMaxLength(7)
                .HasColumnName("FUND_CODE");
            entity.Property(e => e.OrgCd)
                .HasMaxLength(4)
                .HasColumnName("ORG_CD");
            entity.Property(e => e.OrgNm)
                .HasMaxLength(40)
                .HasColumnName("ORG_NM");
            entity.Property(e => e.OrganizationCode)
                .HasMaxLength(7)
                .HasColumnName("ORGANIZATION_CODE");
            entity.Property(e => e.SubFundGroup)
                .HasMaxLength(6)
                .HasColumnName("SUB_FUND_GROUP");
        });

        modelBuilder.Entity<UcdOrganizationDV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("UCD_ORGANIZATION_D_V");

            entity.HasIndex(e => e.DeptCd, "ucpathods_organization_key");

            entity.Property(e => e.DdwLastUpdDt).HasColumnName("DDW_LAST_UPD_DT");
            entity.Property(e => e.DeptActDt).HasColumnName("DEPT_ACT_DT");
            entity.Property(e => e.DeptCd)
                .HasMaxLength(6)
                .HasColumnName("DEPT_CD");
            entity.Property(e => e.DeptEffStatus)
                .HasMaxLength(1)
                .HasColumnName("DEPT_EFF_STATUS");
            entity.Property(e => e.DeptInactDt).HasColumnName("DEPT_INACT_DT");
            entity.Property(e => e.DeptShrtTtl)
                .HasMaxLength(15)
                .HasColumnName("DEPT_SHRT_TTL");
            entity.Property(e => e.DeptTtl)
                .HasMaxLength(40)
                .HasColumnName("DEPT_TTL");
            entity.Property(e => e.DivCd)
                .HasMaxLength(6)
                .HasColumnName("DIV_CD");
            entity.Property(e => e.DivTtl)
                .HasMaxLength(40)
                .HasColumnName("DIV_TTL");
            entity.Property(e => e.LocCd)
                .HasMaxLength(1)
                .HasColumnName("LOC_CD");
            entity.Property(e => e.LocDesc)
                .HasMaxLength(30)
                .HasColumnName("LOC_DESC");
            entity.Property(e => e.OrgCd)
                .HasMaxLength(5)
                .HasColumnName("ORG_CD");
            entity.Property(e => e.OrgDKey)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ORG_D_KEY");
            entity.Property(e => e.OrgEffDt).HasColumnName("ORG_EFF_DT");
            entity.Property(e => e.OrgSrcDesc)
                .HasMaxLength(20)
                .HasColumnName("ORG_SRC_DESC");
            entity.Property(e => e.OrgTtl)
                .HasMaxLength(40)
                .HasColumnName("ORG_TTL");
            entity.Property(e => e.SubDivCd)
                .HasMaxLength(6)
                .HasColumnName("SUB_DIV_CD");
            entity.Property(e => e.SubDivL4Cd)
                .HasMaxLength(6)
                .HasColumnName("SUB_DIV_L4_CD");
            entity.Property(e => e.SubDivL4Ttl)
                .HasMaxLength(40)
                .HasColumnName("SUB_DIV_L4_TTL");
            entity.Property(e => e.SubDivTtl)
                .HasMaxLength(40)
                .HasColumnName("SUB_DIV_TTL");
        });

        modelBuilder.Entity<UcdaptdisV>(entity =>
        {
            entity
                .HasNoKey()
                .ToTable("UCDAPTDIS_V");

            entity.Property(e => e.Academic)
                .HasMaxLength(1)
                .HasColumnName("ACADEMIC");
            entity.Property(e => e.AcademicBasis)
                .HasMaxLength(2)
                .HasColumnName("ACADEMIC_BASIS");
            entity.Property(e => e.AdminSchDiv)
                .HasMaxLength(2)
                .HasColumnName("ADMIN_SCH_DIV");
            entity.Property(e => e.AltHomeDept)
                .HasMaxLength(6)
                .HasColumnName("ALT_HOME_DEPT");
            entity.Property(e => e.ApptBeginDate).HasColumnName("APPT_BEGIN_DATE");
            entity.Property(e => e.ApptDept)
                .HasMaxLength(6)
                .HasColumnName("APPT_DEPT");
            entity.Property(e => e.ApptEndDate).HasColumnName("APPT_END_DATE");
            entity.Property(e => e.ApptFlsaInd)
                .HasMaxLength(1)
                .HasColumnName("APPT_FLSA_IND");
            entity.Property(e => e.ApptNum)
                .HasMaxLength(2)
                .HasColumnName("APPT_NUM");
            entity.Property(e => e.ApptOffScale)
                .HasMaxLength(1)
                .HasColumnName("APPT_OFF_SCALE");
            entity.Property(e => e.ApptPaidOver)
                .HasMaxLength(2)
                .HasColumnName("APPT_PAID_OVER");
            entity.Property(e => e.ApptRepCode)
                .HasMaxLength(1)
                .HasColumnName("APPT_REP_CODE");
            entity.Property(e => e.ApptRepCodeName)
                .HasMaxLength(9)
                .HasColumnName("APPT_REP_CODE_NAME");
            entity.Property(e => e.ApptType)
                .HasMaxLength(1)
                .HasColumnName("APPT_TYPE");
            entity.Property(e => e.ApptTypeName)
                .HasMaxLength(5)
                .HasColumnName("APPT_TYPE_NAME");
            entity.Property(e => e.ApptWosInd)
                .HasMaxLength(1)
                .HasColumnName("APPT_WOS_IND");
            entity.Property(e => e.DistDeptCode)
                .HasMaxLength(6)
                .HasColumnName("DIST_DEPT_CODE");
            entity.Property(e => e.DistDos)
                .HasMaxLength(3)
                .HasColumnName("DIST_DOS");
            entity.Property(e => e.DistFte)
                .HasColumnType("numeric(3, 2)")
                .HasColumnName("DIST_FTE");
            entity.Property(e => e.DistNum)
                .HasColumnType("numeric(2, 0)")
                .HasColumnName("DIST_NUM");
            entity.Property(e => e.DistPayrate)
                .HasColumnType("numeric(9, 4)")
                .HasColumnName("DIST_PAYRATE");
            entity.Property(e => e.DistPercent)
                .HasColumnType("numeric(5, 4)")
                .HasColumnName("DIST_PERCENT");
            entity.Property(e => e.DistStep)
                .HasMaxLength(4)
                .HasColumnName("DIST_STEP");
            entity.Property(e => e.Email)
                .HasMaxLength(60)
                .HasColumnName("EMAIL");
            entity.Property(e => e.EmpName)
                .HasMaxLength(26)
                .HasColumnName("EMP_NAME");
            entity.Property(e => e.EmpOrgAddrRlse)
                .HasMaxLength(1)
                .HasColumnName("EMP_ORG_ADDR_RLSE");
            entity.Property(e => e.EmpOrgPhoneRlse)
                .HasMaxLength(1)
                .HasColumnName("EMP_ORG_PHONE_RLSE");
            entity.Property(e => e.EmpRelCdName)
                .HasMaxLength(30)
                .HasColumnName("EMP_REL_CD_NAME");
            entity.Property(e => e.EmpRelCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_REL_CODE");
            entity.Property(e => e.EmpRepCode)
                .HasMaxLength(1)
                .HasColumnName("EMP_REP_CODE");
            entity.Property(e => e.EmpStatus)
                .HasMaxLength(1)
                .HasColumnName("EMP_STATUS");
            entity.Property(e => e.EmployeeId)
                .HasMaxLength(9)
                .HasColumnName("EMPLOYEE_ID");
            entity.Property(e => e.FauAcct)
                .HasMaxLength(7)
                .HasColumnName("FAU_ACCT");
            entity.Property(e => e.FauChart)
                .HasMaxLength(1)
                .HasColumnName("FAU_CHART");
            entity.Property(e => e.FauObject)
                .HasMaxLength(4)
                .HasColumnName("FAU_OBJECT");
            entity.Property(e => e.FauOpFund)
                .HasMaxLength(6)
                .HasColumnName("FAU_OP_FUND");
            entity.Property(e => e.FauOrgCd)
                .HasMaxLength(4)
                .HasColumnName("FAU_ORG_CD");
            entity.Property(e => e.FauOrgCdLevel1)
                .HasMaxLength(4)
                .HasColumnName("FAU_ORG_CD_LEVEL1");
            entity.Property(e => e.FauOrgCdLevel2)
                .HasMaxLength(4)
                .HasColumnName("FAU_ORG_CD_LEVEL2");
            entity.Property(e => e.FauProject)
                .HasMaxLength(10)
                .HasColumnName("FAU_PROJECT");
            entity.Property(e => e.FauSubacct)
                .HasMaxLength(5)
                .HasColumnName("FAU_SUBACCT");
            entity.Property(e => e.FauSubobj)
                .HasMaxLength(3)
                .HasColumnName("FAU_SUBOBJ");
            entity.Property(e => e.FixedVarCode)
                .HasMaxLength(1)
                .HasColumnName("FIXED_VAR_CODE");
            entity.Property(e => e.Grade)
                .HasMaxLength(2)
                .HasColumnName("GRADE");
            entity.Property(e => e.HireDate).HasColumnName("HIRE_DATE");
            entity.Property(e => e.HomeDept)
                .HasMaxLength(6)
                .HasColumnName("HOME_DEPT");
            entity.Property(e => e.HomePhone)
                .HasMaxLength(10)
                .HasColumnName("HOME_PHONE");
            entity.Property(e => e.LeaveAcrucode)
                .HasMaxLength(1)
                .HasColumnName("LEAVE_ACRUCODE");
            entity.Property(e => e.Location)
                .HasMaxLength(6)
                .HasColumnName("LOCATION");
            entity.Property(e => e.NextSalaryRev)
                .HasMaxLength(1)
                .HasColumnName("NEXT_SALARY_REV");
            entity.Property(e => e.NextSalrevDate).HasColumnName("NEXT_SALREV_DATE");
            entity.Property(e => e.PayBeginDate).HasColumnName("PAY_BEGIN_DATE");
            entity.Property(e => e.PayEndDate).HasColumnName("PAY_END_DATE");
            entity.Property(e => e.PayRate)
                .HasColumnType("numeric(10, 4)")
                .HasColumnName("PAY_RATE");
            entity.Property(e => e.PaySchedule)
                .HasMaxLength(2)
                .HasColumnName("PAY_SCHEDULE");
            entity.Property(e => e.PercentFulltime)
                .HasColumnType("numeric(3, 2)")
                .HasColumnName("PERCENT_FULLTIME");
            entity.Property(e => e.PersonnelPgm)
                .HasMaxLength(1)
                .HasColumnName("PERSONNEL_PGM");
            entity.Property(e => e.PersonnelPgmName)
                .HasMaxLength(7)
                .HasColumnName("PERSONNEL_PGM_NAME");
            entity.Property(e => e.RateCode)
                .HasMaxLength(1)
                .HasColumnName("RATE_CODE");
            entity.Property(e => e.SeparateDate).HasColumnName("SEPARATE_DATE");
            entity.Property(e => e.StepGrade)
                .HasMaxLength(4)
                .HasColumnName("STEP_GRADE");
            entity.Property(e => e.TitleCode)
                .HasMaxLength(4)
                .HasColumnName("TITLE_CODE");
            entity.Property(e => e.TitleNameAbbrv)
                .HasMaxLength(30)
                .HasColumnName("TITLE_NAME_ABBRV");
            entity.Property(e => e.TitleUnitCode)
                .HasMaxLength(2)
                .HasColumnName("TITLE_UNIT_CODE");
            entity.Property(e => e.UcdAdminDept)
                .HasMaxLength(6)
                .HasColumnName("UCD_ADMIN_DEPT");
            entity.Property(e => e.UcdWorkDept)
                .HasMaxLength(6)
                .HasColumnName("UCD_WORK_DEPT");
            entity.Property(e => e.WorkSchDiv)
                .HasMaxLength(2)
                .HasColumnName("WORK_SCH_DIV");
            entity.Property(e => e.WorkStudyPgm)
                .HasMaxLength(1)
                .HasColumnName("WORK_STUDY_PGM");
            entity.Property(e => e.Wosemp)
                .HasMaxLength(1)
                .HasColumnName("WOSEMP");
        });

        modelBuilder.Entity<UcpathItemNote>(entity =>
        {
            entity.HasKey(e => e.NoteId);

            entity.ToTable("UCPathItemNote");

            entity.Property(e => e.NoteId).HasColumnName("noteID");
            entity.Property(e => e.ItemId).HasColumnName("itemID");
            entity.Property(e => e.LoginId)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("loginID");
            entity.Property(e => e.Note)
                .IsUnicode(false)
                .HasColumnName("note");
            entity.Property(e => e.Timestamp)
                .HasColumnType("datetime")
                .HasColumnName("timestamp");
        });

        modelBuilder.Entity<UcpathMissingPerson>(entity =>
        {
            entity.HasKey(e => e.PpsId);

            entity.ToTable("UCPathMissingPerson");

            entity.Property(e => e.PpsId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("pps_id");
            entity.Property(e => e.Name)
                .HasMaxLength(100)
                .IsUnicode(false)
                .HasColumnName("name");
            entity.Property(e => e.Note)
                .HasMaxLength(200)
                .IsUnicode(false)
                .HasColumnName("note");
        });

        modelBuilder.Entity<UcpathOverride>(entity =>
        {
            entity.HasKey(e => e.OverrideId);

            entity.ToTable("UCPathOverride");

            entity.Property(e => e.OverrideId).HasColumnName("override_id");
            entity.Property(e => e.EffectiveDate)
                .HasColumnType("datetime")
                .HasColumnName("effective_date");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_acdmc_federation_flg");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_acdmc_flg");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_acdmc_senate_flg");
            entity.Property(e => e.EmpAcdmcStdtFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_acdmc_stdt_flg");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_faculty_flg");
            entity.Property(e => e.EmpId)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("EMP_ID");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ladder_rank_flg");
            entity.Property(e => e.EmpMgrFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_mgr_flg");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_msp_career_flg");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_msp_career_partialyr_flg");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_msp_casual_flg");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_msp_cntrct_flg");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_msp_flg");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_msp_senior_mgmt_flg");
            entity.Property(e => e.EmpPpsUid)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("emp_pps_uid");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_career_flg");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_career_partialyr_flg");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_casual_flg");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_casual_restricted_flg");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_cntrct_flg");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_flg");
            entity.Property(e => e.EmpSspFloaterFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_floater_flg");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_ssp_per_diem_flg");
            entity.Property(e => e.EmpSupvrFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_supvr_flg");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_teaching_faculty_flg");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(1)
                .IsUnicode(false)
                .HasColumnName("emp_wosemp_flg");
            entity.Property(e => e.EndDate)
                .HasColumnType("datetime")
                .HasColumnName("end_date");
        });

        modelBuilder.Entity<UcpathVerificationItem>(entity =>
        {
            entity.ToTable("UCPathVerificationItem");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.LoginId)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("loginID");
            entity.Property(e => e.Name)
                .HasMaxLength(250)
                .IsUnicode(false)
                .HasColumnName("name");
            entity.Property(e => e.Status)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("status");
            entity.Property(e => e.Timestamp)
                .HasColumnType("datetime")
                .HasColumnName("timestamp");
            entity.Property(e => e.Type)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("type");
            entity.Property(e => e.VerificationType)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("verificationType");
        });

        modelBuilder.Entity<UpdateLog>(entity =>
        {
            entity.ToTable("updateLog");

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.PortionUpdated)
                .HasMaxLength(50)
                .IsUnicode(false)
                .HasColumnName("portionUpdated");
            entity.Property(e => e.Timestamp)
                .HasColumnType("datetime")
                .HasColumnName("timestamp");
        });

        modelBuilder.Entity<VwAccrual>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_accruals");

            entity.Property(e => e.AccrualIdx).HasColumnName("ACCRUAL_IDX");
            entity.Property(e => e.AccrualMonth).HasColumnName("ACCRUAL_MONTH");
            entity.Property(e => e.AccrualYear).HasColumnName("ACCRUAL_YEAR");
            entity.Property(e => e.Asofdate).HasColumnName("ASOFDATE");
            entity.Property(e => e.Descr)
                .HasMaxLength(30)
                .HasColumnName("DESCR");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.PinNm)
                .HasMaxLength(18)
                .HasColumnName("PIN_NM");
            entity.Property(e => e.PinNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_NUM");
            entity.Property(e => e.PinType)
                .HasMaxLength(2)
                .HasColumnName("PIN_TYPE");
            entity.Property(e => e.Type)
                .HasMaxLength(14)
                .IsUnicode(false)
                .HasColumnName("TYPE");
            entity.Property(e => e.UcAccrLimit)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_ACCR_LIMIT");
            entity.Property(e => e.UcCurrBal)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_CURR_BAL");
            entity.Property(e => e.UcPrevBal)
                .HasColumnType("numeric(15, 2)")
                .HasColumnName("UC_PREV_BAL");
        });

        modelBuilder.Entity<VwJobCodeAndGroup>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_JobCodeAndGroup");

            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.JobcodeDesc)
                .HasMaxLength(30)
                .HasColumnName("JOBCODE_DESC");
            entity.Property(e => e.JobcodeShortDesc)
                .HasMaxLength(10)
                .HasColumnName("JOBCODE_SHORT_DESC");
            entity.Property(e => e.JobcodeUnionCode)
                .HasMaxLength(3)
                .HasColumnName("JOBCODE_UNION_CODE");
            entity.Property(e => e.Jobgroup)
                .HasMaxLength(3)
                .HasColumnName("JOBGROUP");
            entity.Property(e => e.JobgroupDesc)
                .HasMaxLength(50)
                .HasColumnName("JOBGROUP_DESC");
        });

        modelBuilder.Entity<VwLoa>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_LOA");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDescription)
                .HasMaxLength(50)
                .HasColumnName("ACTION_DESCRIPTION");
            entity.Property(e => e.ActionReason)
                .HasMaxLength(3)
                .HasColumnName("ACTION_REASON");
            entity.Property(e => e.BgnDt).HasColumnName("BGN_DT");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EndDt).HasColumnName("END_DT");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.LastDateWorked).HasColumnName("LAST_DATE_WORKED");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.PayBeginDt).HasColumnName("PAY_BEGIN_DT");
            entity.Property(e => e.PayEndDt).HasColumnName("PAY_END_DT");
            entity.Property(e => e.ReasonDescription)
                .HasMaxLength(30)
                .HasColumnName("REASON_DESCRIPTION");
            entity.Property(e => e.ReturnDt).HasColumnName("RETURN_DT");
            entity.Property(e => e.StatusDescription)
                .HasMaxLength(30)
                .HasColumnName("STATUS_DESCRIPTION");
            entity.Property(e => e.UcAbsReason)
                .HasMaxLength(3)
                .HasColumnName("UC_ABS_REASON");
            entity.Property(e => e.UcPayReturnDt).HasColumnName("UC_PAY_RETURN_DT");
            entity.Property(e => e.UcReasonDescription)
                .HasMaxLength(29)
                .IsUnicode(false)
                .HasColumnName("UC_REASON_DESCRIPTION");
            entity.Property(e => e.WfStatus)
                .HasMaxLength(1)
                .HasColumnName("WF_STATUS");
        });

        modelBuilder.Entity<VwPerson>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_Person");

            entity.Property(e => e.Birthdate).HasColumnName("BIRTHDATE");
            entity.Property(e => e.CitizenshipStatus)
                .HasMaxLength(30)
                .HasColumnName("CITIZENSHIP_STATUS");
            entity.Property(e => e.CitizenshipStatusCode)
                .HasMaxLength(1)
                .HasColumnName("CITIZENSHIP_STATUS_CODE");
            entity.Property(e => e.Country)
                .HasMaxLength(30)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.EmailAddr)
                .HasMaxLength(70)
                .HasColumnName("EMAIL_ADDR");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FEDERATION_FLG");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FLG");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_SENATE_FLG");
            entity.Property(e => e.EmpAcdmcStdtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_STDT_FLG");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_FACULTY_FLG");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_LADDER_RANK_FLG");
            entity.Property(e => e.EmpMgrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MGR_FLG");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_FLG");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CASUAL_FLG");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CNTRCT_FLG");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_FLG");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_SENIOR_MGMT_FLG");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_FLG");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_FLG");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_RESTRICTED_FLG");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CNTRCT_FLG");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLG");
            entity.Property(e => e.EmpSspFloaterFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLOATER_FLG");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_PER_DIEM_FLG");
            entity.Property(e => e.EmpSupvrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SUPVR_FLG");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_TEACHING_FACULTY_FLG");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_WOSEMP_FLG");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(30)
                .HasColumnName("MIDDLE_NAME");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.OrigHireDt).HasColumnName("ORIG_HIRE_DT");
            entity.Property(e => e.PpsId)
                .HasMaxLength(254)
                .HasColumnName("PPS_ID");
        });

        modelBuilder.Entity<VwPersonAccrual>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_PersonAccruals");

            entity.Property(e => e.AccrualDesc)
                .HasMaxLength(30)
                .HasColumnName("ACCRUAL_DESC");
            entity.Property(e => e.AccrualIdx).HasColumnName("ACCRUAL_IDX");
            entity.Property(e => e.AccrualMonth).HasColumnName("ACCRUAL_MONTH");
            entity.Property(e => e.AccrualYear).HasColumnName("ACCRUAL_YEAR");
            entity.Property(e => e.Asofdate).HasColumnName("ASOFDATE");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.OrderNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ORDER_NUM");
            entity.Property(e => e.PinCode)
                .HasMaxLength(22)
                .HasColumnName("PIN_CODE");
            entity.Property(e => e.PinNm)
                .HasMaxLength(18)
                .HasColumnName("PIN_NM");
            entity.Property(e => e.PinNum)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("PIN_NUM");
            entity.Property(e => e.PinType)
                .HasMaxLength(2)
                .HasColumnName("PIN_TYPE");
            entity.Property(e => e.Type)
                .HasMaxLength(14)
                .IsUnicode(false)
                .HasColumnName("TYPE");
            entity.Property(e => e.UcAccrLimit)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_ACCR_LIMIT");
            entity.Property(e => e.UcAprMaxInd)
                .HasMaxLength(1)
                .HasColumnName("UC_APR_MAX_IND");
            entity.Property(e => e.UcCurrBal)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_CURR_BAL");
            entity.Property(e => e.UcPrdAccrual)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_PRD_ACCRUAL");
            entity.Property(e => e.UcPrdAdjusted)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_PRD_ADJUSTED");
            entity.Property(e => e.UcPrdTaken)
                .HasColumnType("numeric(14, 2)")
                .HasColumnName("UC_PRD_TAKEN");
            entity.Property(e => e.UcPrevBal)
                .HasColumnType("numeric(15, 2)")
                .HasColumnName("UC_PREV_BAL");
        });

        modelBuilder.Entity<VwPersonJobPosition>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_PersonJobPosition");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDt).HasColumnName("ACTION_DT");
            entity.Property(e => e.AnnualRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ANNUAL_RT");
            entity.Property(e => e.Birthdate).HasColumnName("BIRTHDATE");
            entity.Property(e => e.CitizenshipStatus)
                .HasMaxLength(30)
                .HasColumnName("CITIZENSHIP_STATUS");
            entity.Property(e => e.CitizenshipStatusCode)
                .HasMaxLength(1)
                .HasColumnName("CITIZENSHIP_STATUS_CODE");
            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.Country)
                .HasMaxLength(30)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.DeptCd)
                .HasMaxLength(6)
                .HasColumnName("DEPT_CD");
            entity.Property(e => e.DeptDesc)
                .HasMaxLength(40)
                .HasColumnName("DEPT_DESC");
            entity.Property(e => e.DeptShortDesc)
                .HasMaxLength(15)
                .HasColumnName("DEPT_SHORT_DESC");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.EffDateActive).HasColumnName("EFF_DATE_ACTIVE");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Effseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EFFSEQ");
            entity.Property(e => e.EmailAddr)
                .HasMaxLength(70)
                .HasColumnName("EMAIL_ADDR");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FEDERATION_FLG");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FLG");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_SENATE_FLG");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_FACULTY_FLG");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_LADDER_RANK_FLG");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_FLG");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CASUAL_FLG");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CNTRCT_FLG");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_FLG");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_SENIOR_MGMT_FLG");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_FLG");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_FLG");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_RESTRICTED_FLG");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CNTRCT_FLG");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLG");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_PER_DIEM_FLG");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_TEACHING_FACULTY_FLG");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_WOSEMP_FLG");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.EmplStatus)
                .HasMaxLength(1)
                .HasColumnName("EMPL_STATUS");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.ExpectedEndDate).HasColumnName("EXPECTED_END_DATE");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.Fte)
                .HasColumnType("numeric(7, 6)")
                .HasColumnName("FTE");
            entity.Property(e => e.Grade)
                .HasMaxLength(3)
                .HasColumnName("GRADE");
            entity.Property(e => e.HourlyRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("HOURLY_RT");
            entity.Property(e => e.Isprimary).HasColumnName("ISPRIMARY");
            entity.Property(e => e.JobStatus)
                .HasMaxLength(1)
                .HasColumnName("JOB_STATUS");
            entity.Property(e => e.JobStatus1)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("JobStatus");
            entity.Property(e => e.JobStatusDesc)
                .HasMaxLength(30)
                .HasColumnName("JOB_STATUS_DESC");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.JobcodeDesc)
                .HasMaxLength(30)
                .HasColumnName("JOBCODE_DESC");
            entity.Property(e => e.JobcodeShortDesc)
                .HasMaxLength(10)
                .HasColumnName("JOBCODE_SHORT_DESC");
            entity.Property(e => e.JobcodeUnionCode)
                .HasMaxLength(3)
                .HasColumnName("JOBCODE_UNION_CODE");
            entity.Property(e => e.Jobgroup)
                .HasMaxLength(3)
                .HasColumnName("JOBGROUP");
            entity.Property(e => e.JobgroupDesc)
                .HasMaxLength(50)
                .HasColumnName("JOBGROUP_DESC");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.ManuallySeparated)
                .HasMaxLength(2)
                .HasColumnName("MANUALLY_SEPARATED");
            entity.Property(e => e.MonthlyRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("MONTHLY_RT");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.OrigHireDt).HasColumnName("ORIG_HIRE_DT");
            entity.Property(e => e.PositionAction)
                .HasMaxLength(3)
                .HasColumnName("POSITION_ACTION");
            entity.Property(e => e.PositionActionDt).HasColumnName("POSITION_ACTION_DT");
            entity.Property(e => e.PositionDeptDesc)
                .HasMaxLength(40)
                .HasColumnName("POSITION_DEPT_DESC");
            entity.Property(e => e.PositionDeptShortDesc)
                .HasMaxLength(15)
                .HasColumnName("POSITION_DEPT_SHORT_DESC");
            entity.Property(e => e.PositionDeptid)
                .HasMaxLength(10)
                .HasColumnName("POSITION_DEPTID");
            entity.Property(e => e.PositionDesc)
                .HasMaxLength(30)
                .HasColumnName("POSITION_DESC");
            entity.Property(e => e.PositionEffdt).HasColumnName("POSITION_EFFDT");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PositionShortDesc)
                .HasMaxLength(10)
                .HasColumnName("POSITION_SHORT_DESC");
            entity.Property(e => e.PositionStatus)
                .HasMaxLength(1)
                .HasColumnName("POSITION_STATUS");
            entity.Property(e => e.PpsId)
                .HasMaxLength(254)
                .HasColumnName("PPS_ID");
            entity.Property(e => e.Primaryindex)
                .HasMaxLength(2)
                .HasColumnName("PRIMARYINDEX");
            entity.Property(e => e.ReportsTo)
                .HasMaxLength(8)
                .HasColumnName("REPORTS_TO");
            entity.Property(e => e.SubDivCd)
                .HasMaxLength(6)
                .HasColumnName("SUB_DIV_CD");
            entity.Property(e => e.SubDivDesc)
                .HasMaxLength(40)
                .HasColumnName("SUB_DIV_DESC");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
        });

        modelBuilder.Entity<VwPersonJobPositionAll>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_PersonJobPositionAll");

            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDescr)
                .HasMaxLength(50)
                .HasColumnName("ACTION_DESCR");
            entity.Property(e => e.ActionDt).HasColumnName("ACTION_DT");
            entity.Property(e => e.AnnualRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ANNUAL_RT");
            entity.Property(e => e.Birthdate).HasColumnName("BIRTHDATE");
            entity.Property(e => e.CitizenshipStatus)
                .HasMaxLength(30)
                .HasColumnName("CITIZENSHIP_STATUS");
            entity.Property(e => e.CitizenshipStatusCode)
                .HasMaxLength(1)
                .HasColumnName("CITIZENSHIP_STATUS_CODE");
            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.Country)
                .HasMaxLength(30)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.DeptCd)
                .HasMaxLength(6)
                .HasColumnName("DEPT_CD");
            entity.Property(e => e.DeptDesc)
                .HasMaxLength(40)
                .HasColumnName("DEPT_DESC");
            entity.Property(e => e.DeptShortDesc)
                .HasMaxLength(15)
                .HasColumnName("DEPT_SHORT_DESC");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.EffDateActive).HasColumnName("EFF_DATE_ACTIVE");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Effseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EFFSEQ");
            entity.Property(e => e.EmailAddr)
                .HasMaxLength(70)
                .HasColumnName("EMAIL_ADDR");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FEDERATION_FLG");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FLG");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_SENATE_FLG");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_FACULTY_FLG");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_LADDER_RANK_FLG");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_FLG");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CASUAL_FLG");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CNTRCT_FLG");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_FLG");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_SENIOR_MGMT_FLG");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_FLG");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_FLG");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_RESTRICTED_FLG");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CNTRCT_FLG");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLG");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_PER_DIEM_FLG");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_TEACHING_FACULTY_FLG");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_WOSEMP_FLG");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.EmplStatus)
                .HasMaxLength(1)
                .HasColumnName("EMPL_STATUS");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.ExpectedEndDate).HasColumnName("EXPECTED_END_DATE");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.Fte)
                .HasColumnType("numeric(7, 6)")
                .HasColumnName("FTE");
            entity.Property(e => e.Grade)
                .HasMaxLength(3)
                .HasColumnName("GRADE");
            entity.Property(e => e.HourlyRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("HOURLY_RT");
            entity.Property(e => e.Isprimary).HasColumnName("ISPRIMARY");
            entity.Property(e => e.JobStatus)
                .HasMaxLength(1)
                .HasColumnName("JOB_STATUS");
            entity.Property(e => e.JobStatus1)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("JobStatus");
            entity.Property(e => e.JobStatusDesc)
                .HasMaxLength(30)
                .HasColumnName("JOB_STATUS_DESC");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.JobcodeDesc)
                .HasMaxLength(30)
                .HasColumnName("JOBCODE_DESC");
            entity.Property(e => e.JobcodeShortDesc)
                .HasMaxLength(10)
                .HasColumnName("JOBCODE_SHORT_DESC");
            entity.Property(e => e.JobcodeUnionCode)
                .HasMaxLength(3)
                .HasColumnName("JOBCODE_UNION_CODE");
            entity.Property(e => e.Jobgroup)
                .HasMaxLength(3)
                .HasColumnName("JOBGROUP");
            entity.Property(e => e.JobgroupDesc)
                .HasMaxLength(50)
                .HasColumnName("JOBGROUP_DESC");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.ManuallySeparated)
                .HasMaxLength(2)
                .HasColumnName("MANUALLY_SEPARATED");
            entity.Property(e => e.MonthlyRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("MONTHLY_RT");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.OrigHireDt).HasColumnName("ORIG_HIRE_DT");
            entity.Property(e => e.PositionAction)
                .HasMaxLength(3)
                .HasColumnName("POSITION_ACTION");
            entity.Property(e => e.PositionActionDt).HasColumnName("POSITION_ACTION_DT");
            entity.Property(e => e.PositionDeptDesc)
                .HasMaxLength(40)
                .HasColumnName("POSITION_DEPT_DESC");
            entity.Property(e => e.PositionDeptShortDesc)
                .HasMaxLength(15)
                .HasColumnName("POSITION_DEPT_SHORT_DESC");
            entity.Property(e => e.PositionDeptid)
                .HasMaxLength(10)
                .HasColumnName("POSITION_DEPTID");
            entity.Property(e => e.PositionDesc)
                .HasMaxLength(30)
                .HasColumnName("POSITION_DESC");
            entity.Property(e => e.PositionEffdt).HasColumnName("POSITION_EFFDT");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PositionShortDesc)
                .HasMaxLength(10)
                .HasColumnName("POSITION_SHORT_DESC");
            entity.Property(e => e.PositionStatus)
                .HasMaxLength(1)
                .HasColumnName("POSITION_STATUS");
            entity.Property(e => e.Primaryindex)
                .HasMaxLength(2)
                .HasColumnName("PRIMARYINDEX");
            entity.Property(e => e.ReportsTo)
                .HasMaxLength(8)
                .HasColumnName("REPORTS_TO");
            entity.Property(e => e.SubDivCd)
                .HasMaxLength(6)
                .HasColumnName("SUB_DIV_CD");
            entity.Property(e => e.SubDivDesc)
                .HasMaxLength(40)
                .HasColumnName("SUB_DIV_DESC");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
        });

        modelBuilder.Entity<VwRankStepEthnicityPayRate>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_rankStep_ethnicity_payRate");

            entity.Property(e => e.EthsexEthnicity)
                .HasMaxLength(40)
                .IsUnicode(false)
                .HasColumnName("ethsex_ethnicity");
            entity.Property(e => e.EthsexPayRate)
                .HasColumnType("numeric(12, 4)")
                .HasColumnName("ethsex_payRate");
            entity.Property(e => e.RankStep)
                .HasMaxLength(42)
                .IsUnicode(false)
                .HasColumnName("Rank_Step");
        });

        modelBuilder.Entity<VwStipend>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_stipends");

            entity.Property(e => e.AddlPayFrequency)
                .HasMaxLength(1)
                .HasColumnName("ADDL_PAY_FREQUENCY");
            entity.Property(e => e.AddlSeq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("ADDL_SEQ");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.EarningsEndDt).HasColumnName("EARNINGS_END_DT");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.Erncd)
                .HasMaxLength(3)
                .HasColumnName("ERNCD");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .HasColumnName("FIRST_NAME");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.LastName)
                .HasMaxLength(30)
                .HasColumnName("LAST_NAME");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.NameDisplay)
                .HasMaxLength(60)
                .HasColumnName("NAME_DISPLAY");
            entity.Property(e => e.OthPay)
                .HasColumnType("numeric(10, 2)")
                .HasColumnName("OTH_PAY");
            entity.Property(e => e.PayPeriod1)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD1");
            entity.Property(e => e.PayPeriod2)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD2");
            entity.Property(e => e.PayPeriod3)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD3");
            entity.Property(e => e.PayPeriod4)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD4");
            entity.Property(e => e.PayPeriod5)
                .HasMaxLength(1)
                .HasColumnName("PAY_PERIOD5");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PsAddlPaySvmSeqMrf).HasColumnName("PS_ADDL_PAY__SVM_SEQ_MRF");
            entity.Property(e => e.PsAddlPaySvmSeqNum).HasColumnName("PS_ADDL_PAY__SVM_SEQ_NUM");
        });

        modelBuilder.Entity<VwUserinfoUser>(entity =>
        {
            entity
                .HasNoKey()
                .ToView("vw_userinfo_user");

            entity.Property(e => e.AaudUserId).HasColumnName("aaudUserID");
            entity.Property(e => e.Action)
                .HasMaxLength(3)
                .HasColumnName("ACTION");
            entity.Property(e => e.ActionDt).HasColumnName("ACTION_DT");
            entity.Property(e => e.Added)
                .HasColumnType("datetime")
                .HasColumnName("added");
            entity.Property(e => e.AnnualRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("ANNUAL_RT");
            entity.Property(e => e.Birthdate).HasColumnName("BIRTHDATE");
            entity.Property(e => e.CitizenshipStatus)
                .HasMaxLength(30)
                .HasColumnName("CITIZENSHIP_STATUS");
            entity.Property(e => e.CitizenshipStatusCode)
                .HasMaxLength(1)
                .HasColumnName("CITIZENSHIP_STATUS_CODE");
            entity.Property(e => e.ClassIndc)
                .HasMaxLength(1)
                .HasColumnName("CLASS_INDC");
            entity.Property(e => e.ClientId)
                .HasMaxLength(11)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("clientID");
            entity.Property(e => e.Country)
                .HasMaxLength(30)
                .HasColumnName("COUNTRY");
            entity.Property(e => e.CountryCode)
                .HasMaxLength(3)
                .HasColumnName("COUNTRY_CODE");
            entity.Property(e => e.Current).HasColumnName("current");
            entity.Property(e => e.CurrentEmployee).HasColumnName("current_employee");
            entity.Property(e => e.CurrentStudent).HasColumnName("current_student");
            entity.Property(e => e.DeptCd)
                .HasMaxLength(6)
                .HasColumnName("DEPT_CD");
            entity.Property(e => e.DeptDesc)
                .HasMaxLength(40)
                .HasColumnName("DEPT_DESC");
            entity.Property(e => e.DeptShortDesc)
                .HasMaxLength(15)
                .HasColumnName("DEPT_SHORT_DESC");
            entity.Property(e => e.Deptid)
                .HasMaxLength(10)
                .HasColumnName("DEPTID");
            entity.Property(e => e.DisplayFirstName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("display_first_name");
            entity.Property(e => e.DisplayFullName)
                .HasMaxLength(91)
                .IsUnicode(false)
                .HasColumnName("display_full_name");
            entity.Property(e => e.DisplayLastName)
                .HasMaxLength(60)
                .IsUnicode(false)
                .HasColumnName("display_last_name");
            entity.Property(e => e.DisplayMiddleName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("display_middle_name");
            entity.Property(e => e.EffDateActive).HasColumnName("EFF_DATE_ACTIVE");
            entity.Property(e => e.Effdt).HasColumnName("EFFDT");
            entity.Property(e => e.Effseq)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EFFSEQ");
            entity.Property(e => e.EmailAddr)
                .HasMaxLength(70)
                .HasColumnName("EMAIL_ADDR");
            entity.Property(e => e.EmpAcdmcFederationFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FEDERATION_FLG");
            entity.Property(e => e.EmpAcdmcFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_FLG");
            entity.Property(e => e.EmpAcdmcSenateFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_ACDMC_SENATE_FLG");
            entity.Property(e => e.EmpAltDeptCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_alt_dept_code");
            entity.Property(e => e.EmpCbuc)
                .HasMaxLength(3)
                .IsUnicode(false)
                .HasColumnName("emp_cbuc");
            entity.Property(e => e.EmpClientid)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("emp_clientid");
            entity.Property(e => e.EmpEffortHomeDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_effort_home_dept");
            entity.Property(e => e.EmpEffortTitleCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("emp_effort_title_code");
            entity.Property(e => e.EmpFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_FACULTY_FLG");
            entity.Property(e => e.EmpHomeDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_home_dept");
            entity.Property(e => e.EmpLadderRankFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_LADDER_RANK_FLG");
            entity.Property(e => e.EmpMspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_FLG");
            entity.Property(e => e.EmpMspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpMspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CASUAL_FLG");
            entity.Property(e => e.EmpMspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_CNTRCT_FLG");
            entity.Property(e => e.EmpMspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_FLG");
            entity.Property(e => e.EmpMspSeniorMgmtFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_MSP_SENIOR_MGMT_FLG");
            entity.Property(e => e.EmpPKey)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_pKey");
            entity.Property(e => e.EmpPrimaryTitle)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("emp_primary_title");
            entity.Property(e => e.EmpSchoolDivision)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_school_division");
            entity.Property(e => e.EmpSspCareerFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_FLG");
            entity.Property(e => e.EmpSspCareerPartialyrFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CAREER_PARTIALYR_FLG");
            entity.Property(e => e.EmpSspCasualFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_FLG");
            entity.Property(e => e.EmpSspCasualRestrictedFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CASUAL_RESTRICTED_FLG");
            entity.Property(e => e.EmpSspCntrctFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_CNTRCT_FLG");
            entity.Property(e => e.EmpSspFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_FLG");
            entity.Property(e => e.EmpSspPerDiemFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_SSP_PER_DIEM_FLG");
            entity.Property(e => e.EmpStatus)
                .HasMaxLength(1)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_status");
            entity.Property(e => e.EmpTeachingFacultyFlg)
                .HasMaxLength(1)
                .HasColumnName("EMP_TEACHING_FACULTY_FLG");
            entity.Property(e => e.EmpTeachingHomeDept)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("emp_teaching_home_dept");
            entity.Property(e => e.EmpTeachingPercentFulltime)
                .HasColumnType("numeric(5, 4)")
                .HasColumnName("emp_teaching_percent_fulltime");
            entity.Property(e => e.EmpTeachingTitleCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("emp_teaching_title_code");
            entity.Property(e => e.EmpTermCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("emp_term_code");
            entity.Property(e => e.EmpWosempFlg)
                .HasMaxLength(11)
                .HasColumnName("EMP_WOSEMP_FLG");
            entity.Property(e => e.EmplRcd)
                .HasColumnType("numeric(38, 0)")
                .HasColumnName("EMPL_RCD");
            entity.Property(e => e.EmplStatus)
                .HasMaxLength(1)
                .HasColumnName("EMPL_STATUS");
            entity.Property(e => e.Emplid)
                .HasMaxLength(11)
                .HasColumnName("EMPLID");
            entity.Property(e => e.EmployeeId)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("employee_id");
            entity.Property(e => e.EmployeePKey)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("employee_pKey");
            entity.Property(e => e.EmployeeTerm).HasColumnName("employee_term");
            entity.Property(e => e.ExpectedEndDate).HasColumnName("EXPECTED_END_DATE");
            entity.Property(e => e.FirstName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("first_name");
            entity.Property(e => e.FlagsAcademic).HasColumnName("flags_academic");
            entity.Property(e => e.FlagsClientid)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("flags_clientid");
            entity.Property(e => e.FlagsConfidential).HasColumnName("flags_confidential");
            entity.Property(e => e.FlagsPKey)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("flags_pKey");
            entity.Property(e => e.FlagsRossStudent).HasColumnName("flags_ross_student");
            entity.Property(e => e.FlagsStaff).HasColumnName("flags_staff");
            entity.Property(e => e.FlagsStudent).HasColumnName("flags_student");
            entity.Property(e => e.FlagsSvmPeople).HasColumnName("flags_svm_people");
            entity.Property(e => e.FlagsSvmStudent).HasColumnName("flags_svm_student");
            entity.Property(e => e.FlagsTeachingFaculty).HasColumnName("flags_teaching_faculty");
            entity.Property(e => e.FlagsTermCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("flags_term_code");
            entity.Property(e => e.FlagsWosemp).HasColumnName("flags_wosemp");
            entity.Property(e => e.FlsaStatus)
                .HasMaxLength(1)
                .HasColumnName("FLSA_STATUS");
            entity.Property(e => e.Fte)
                .HasColumnType("numeric(7, 6)")
                .HasColumnName("FTE");
            entity.Property(e => e.Future).HasColumnName("future");
            entity.Property(e => e.FutureEmployee).HasColumnName("future_employee");
            entity.Property(e => e.FutureStudent).HasColumnName("future_student");
            entity.Property(e => e.Grade)
                .HasMaxLength(3)
                .HasColumnName("GRADE");
            entity.Property(e => e.HourlyRt)
                .HasColumnType("numeric(18, 6)")
                .HasColumnName("HOURLY_RT");
            entity.Property(e => e.IamId)
                .HasMaxLength(10)
                .IsUnicode(false)
                .HasColumnName("iam_id");
            entity.Property(e => e.Inactivated)
                .HasColumnType("datetime")
                .HasColumnName("inactivated");
            entity.Property(e => e.Isprimary).HasColumnName("ISPRIMARY");
            entity.Property(e => e.JobStatus)
                .HasMaxLength(1)
                .HasColumnName("JOB_STATUS");
            entity.Property(e => e.JobStatus1)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("JobStatus");
            entity.Property(e => e.JobStatusDesc)
                .HasMaxLength(30)
                .HasColumnName("JOB_STATUS_DESC");
            entity.Property(e => e.Jobcode)
                .HasMaxLength(6)
                .HasColumnName("JOBCODE");
            entity.Property(e => e.JobcodeDesc)
                .HasMaxLength(30)
                .HasColumnName("JOBCODE_DESC");
            entity.Property(e => e.JobcodeShortDesc)
                .HasMaxLength(10)
                .HasColumnName("JOBCODE_SHORT_DESC");
            entity.Property(e => e.JobcodeUnionCode)
                .HasMaxLength(3)
                .HasColumnName("JOBCODE_UNION_CODE");
            entity.Property(e => e.Jobgroup)
                .HasMaxLength(3)
                .HasColumnName("JOBGROUP");
            entity.Property(e => e.JobgroupDesc)
                .HasMaxLength(50)
                .HasColumnName("JOBGROUP_DESC");
            entity.Property(e => e.LastName)
                .HasMaxLength(60)
                .IsUnicode(false)
                .HasColumnName("last_name");
            entity.Property(e => e.LoginId)
                .HasMaxLength(18)
                .IsUnicode(false)
                .HasColumnName("loginID");
            entity.Property(e => e.MailId)
                .HasMaxLength(32)
                .IsUnicode(false)
                .HasColumnName("mailID");
            entity.Property(e => e.ManuallySeparated)
                .HasMaxLength(2)
                .HasColumnName("MANUALLY_SEPARATED");
            entity.Property(e => e.MiddleName)
                .HasMaxLength(30)
                .IsUnicode(false)
                .HasColumnName("middle_name");
            entity.Property(e => e.MivId).HasColumnName("miv_id");
            entity.Property(e => e.MonthlyRt)
                .HasColumnType("numeric(18, 3)")
                .HasColumnName("MONTHLY_RT");
            entity.Property(e => e.MothraId)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("mothraID");
            entity.Property(e => e.Name)
                .HasMaxLength(50)
                .HasColumnName("NAME");
            entity.Property(e => e.OrigHireDt).HasColumnName("ORIG_HIRE_DT");
            entity.Property(e => e.Pidm)
                .HasMaxLength(8)
                .IsUnicode(false)
                .HasColumnName("PIDM");
            entity.Property(e => e.PositionAction)
                .HasMaxLength(3)
                .HasColumnName("POSITION_ACTION");
            entity.Property(e => e.PositionActionDt).HasColumnName("POSITION_ACTION_DT");
            entity.Property(e => e.PositionDeptDesc)
                .HasMaxLength(40)
                .HasColumnName("POSITION_DEPT_DESC");
            entity.Property(e => e.PositionDeptShortDesc)
                .HasMaxLength(15)
                .HasColumnName("POSITION_DEPT_SHORT_DESC");
            entity.Property(e => e.PositionDeptid)
                .HasMaxLength(10)
                .HasColumnName("POSITION_DEPTID");
            entity.Property(e => e.PositionDesc)
                .HasMaxLength(30)
                .HasColumnName("POSITION_DESC");
            entity.Property(e => e.PositionEffdt).HasColumnName("POSITION_EFFDT");
            entity.Property(e => e.PositionNbr)
                .HasMaxLength(8)
                .HasColumnName("POSITION_NBR");
            entity.Property(e => e.PositionShortDesc)
                .HasMaxLength(10)
                .HasColumnName("POSITION_SHORT_DESC");
            entity.Property(e => e.PositionStatus)
                .HasMaxLength(1)
                .HasColumnName("POSITION_STATUS");
            entity.Property(e => e.PpsId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("pps_id");
            entity.Property(e => e.Primaryindex)
                .HasMaxLength(2)
                .HasColumnName("PRIMARYINDEX");
            entity.Property(e => e.ReportsTo)
                .HasMaxLength(8)
                .HasColumnName("REPORTS_TO");
            entity.Property(e => e.ReportsToName)
                .HasMaxLength(61)
                .HasColumnName("reportsToName");
            entity.Property(e => e.ReportsToPosition)
                .HasMaxLength(30)
                .HasColumnName("reportsToPosition");
            entity.Property(e => e.Ross).HasColumnName("ross");
            entity.Property(e => e.SpridenId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("spriden_id");
            entity.Property(e => e.StudentPKey)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("student_pKey");
            entity.Property(e => e.StudentTerm).HasColumnName("student_term");
            entity.Property(e => e.StudentsClassLevel)
                .HasMaxLength(2)
                .IsUnicode(false)
                .HasColumnName("students_class_level");
            entity.Property(e => e.StudentsClientid)
                .HasMaxLength(11)
                .IsUnicode(false)
                .HasColumnName("students_clientid");
            entity.Property(e => e.StudentsCollCode1)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("students_coll_code_1");
            entity.Property(e => e.StudentsCollCode2)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("students_coll_code_2");
            entity.Property(e => e.StudentsDegreeCode1)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("students_degree_code_1");
            entity.Property(e => e.StudentsDegreeCode2)
                .HasMaxLength(6)
                .IsUnicode(false)
                .HasColumnName("students_degree_code_2");
            entity.Property(e => e.StudentsLevelCode1)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("students_level_code_1");
            entity.Property(e => e.StudentsLevelCode2)
                .HasMaxLength(2)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("students_level_code_2");
            entity.Property(e => e.StudentsMajorCode1)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("students_major_code_1");
            entity.Property(e => e.StudentsMajorCode2)
                .HasMaxLength(4)
                .IsUnicode(false)
                .HasColumnName("students_major_code_2");
            entity.Property(e => e.StudentsPKey)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("students_pKey");
            entity.Property(e => e.StudentsTermCode)
                .HasMaxLength(6)
                .IsUnicode(false)
                .IsFixedLength()
                .HasColumnName("students_term_code");
            entity.Property(e => e.SubDivCd)
                .HasMaxLength(6)
                .HasColumnName("SUB_DIV_CD");
            entity.Property(e => e.SubDivDesc)
                .HasMaxLength(40)
                .HasColumnName("SUB_DIV_DESC");
            entity.Property(e => e.UnexId)
                .HasMaxLength(9)
                .IsUnicode(false)
                .HasColumnName("unex_id");
            entity.Property(e => e.UnionCd)
                .HasMaxLength(3)
                .HasColumnName("UNION_CD");
            entity.Property(e => e.VmacsId).HasColumnName("vmacs_id");
            entity.Property(e => e.VmcasId)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("vmcas_id");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
