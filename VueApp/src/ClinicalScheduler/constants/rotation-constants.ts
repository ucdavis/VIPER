import type { GradeMode } from "../types/management-types"

const GRADE_MODE_OPTIONS: { label: string; value: GradeMode }[] = [
    { label: "Letter Only", value: "letter" },
    { label: "Pass/No Pass Only", value: "pnp" },
    { label: "Letter or Pass/No Pass", value: "any" },
]

const gradeModeName = (mode: string | null) => GRADE_MODE_OPTIONS.find((o) => o.value === mode)?.label ?? ""

/**
 * Rotation names to exclude from display (case-insensitive)
 * These rotations will be filtered out from dropdowns and schedule displays
 */
const EXCLUDED_ROTATION_NAMES = ["vacation"]

/**
 * Check if a rotation name should be excluded
 * @param rotationName The rotation name to check
 * @returns True if the rotation should be excluded
 */
function isRotationExcluded(rotationName: string | undefined | null): boolean {
    if (!rotationName) {
        return false
    }
    return EXCLUDED_ROTATION_NAMES.some((excluded) => rotationName.toLowerCase() === excluded.toLowerCase())
}

export { EXCLUDED_ROTATION_NAMES, GRADE_MODE_OPTIONS, gradeModeName, isRotationExcluded }
