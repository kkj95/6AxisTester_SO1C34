using System;

namespace FZ4P
{
    public class LinCompCoefAKM
    {
        private const int MAX_TARGET_CODE = 4095;
        private const double QUAD_SCALE = 1048576.0;
        private const double LINEAR_SCALE = 256.0;
        private const double OFFSET_SCALE = 8.0;

        /// <summary>
        /// Calculate linearity compensation coefficients.
        /// </summary>
        /// <returns>0(Success) / 1(Error)</returns>
        public int Cal_LinComp_Coef( double[] dbTargetPosi, double[] dbLensPosi, byte[] ucResultCoef)
        {
            if (!ValidateData(dbTargetPosi, dbLensPosi, ucResultCoef))
                return 1;

            int numData = dbTargetPosi.Length;

            double[] dbCoefLin = new double[2];
            double[] dbCoefQuad = new double[3];
            double[] dbCoefErr = new double[3];

            // Calculate coefficients of first order approximation.
            double deltaLens =
                dbLensPosi[0] - dbLensPosi[numData - 1];

            if (deltaLens == 0)
                return 1;

            dbCoefLin[1] =
                (dbTargetPosi[0] - dbTargetPosi[numData - 1])
                / deltaLens;

            dbCoefLin[0] =
                dbTargetPosi[0] -
                (dbCoefLin[1] * dbLensPosi[0]);

            // Calculate second order approximation.
            if (!Polynomial(dbLensPosi, dbTargetPosi, 3, dbCoefQuad))
                return 1;

            // Calculate coefficients of error data.
            dbCoefErr[2] = dbCoefQuad[2];
            dbCoefErr[1] = dbCoefQuad[1] - dbCoefLin[1];
            dbCoefErr[0] = dbCoefQuad[0] - dbCoefLin[0];

            double[] dbLensError = new double[numData];

            for (int i = 0; i < numData; i++)
            {
                dbLensError[i] = dbCoefErr[2] * dbLensPosi[i] * dbLensPosi[i]
                    + dbCoefErr[1] * dbLensPosi[i]
                    + dbCoefErr[0];
            }

            // Calculate linearity compensation coefficients.
            double[] dbCoefComp = new double[3];

            if (!Polynomial(dbTargetPosi, dbLensError, 3, dbCoefComp))
                return 1;

            // Convert fixed point.
            short[] shCoefComp = new short[3];

            shCoefComp[0] = unchecked((short)AKM_Round(dbCoefComp[2] * QUAD_SCALE));

            shCoefComp[1] = unchecked((short)AKM_Round(dbCoefComp[1] * LINEAR_SCALE + shCoefComp[0]));

            shCoefComp[2] = unchecked((short)AKM_Round(dbCoefComp[0] / OFFSET_SCALE));

            // Convert for AK7322C register.
            ucResultCoef[0] = unchecked((byte)(shCoefComp[0] >> 1));

            ucResultCoef[1] = unchecked((byte)( ((shCoefComp[0] & 0x0001) << 7) + (shCoefComp[1] & 0x7F)) );

            ucResultCoef[2] = unchecked((byte)shCoefComp[2]);

            return 0;
        }

        /// <summary>
        /// Checking linearity compensation coefficient.
        /// </summary>
        /// <returns>
        /// Target code where the error is maximum / -1(Error)
        /// </returns>
        public short Check_LinComp_Coef( double[] dbTargetPosi, double[] dbLensPosi, byte[] ucResultCoef, ref double dbMaxError)
        {
            if (!ValidateData(dbTargetPosi, dbLensPosi, ucResultCoef))
                return -1;

            int numData = dbTargetPosi.Length;

            double[] dbCheckCoefLin = new double[2];
            double[] dbCheckCoefQuad = new double[3];

            // Calculate first order approximation.
            double deltaTarget =
                dbTargetPosi[0] - dbTargetPosi[numData - 1];

            if (deltaTarget == 0)
                return -1;

            dbCheckCoefLin[1] =
                (dbLensPosi[0] - dbLensPosi[numData - 1])
                / deltaTarget;

            dbCheckCoefLin[0] =
                dbLensPosi[0] -
                (dbCheckCoefLin[1] * dbTargetPosi[0]);

            // Calculate second order approximation.
            if (!Polynomial(dbTargetPosi, dbLensPosi, 3, dbCheckCoefQuad))
                return -1;

            // Decode register values.
            short[] shCoefComp = new short[3];

            shCoefComp[0] = (short)( (unchecked((sbyte)ucResultCoef[0]) << 1) + ((ucResultCoef[1] & 0x80) >> 7));

            shCoefComp[1] = (short)( unchecked((sbyte)( (ucResultCoef[1] & 0x7F) << 1)) >> 1);

            shCoefComp[2] = unchecked((sbyte)ucResultCoef[2]);

            // Convert actual coefficients.
            double[] dbCoefComp = new double[3];

            dbCoefComp[0] = shCoefComp[0] / QUAD_SCALE;

            dbCoefComp[1] = (shCoefComp[1] - shCoefComp[0]) / LINEAR_SCALE;

            dbCoefComp[2] = shCoefComp[2] * OFFSET_SCALE;

            short shErrorTarget = 0;

            // Calculate maximum error after compensation.
            for (int i = 0; i <= MAX_TARGET_CODE; i++)
            {
                // Expected lens position.
                double dbExpectLens = dbCheckCoefLin[1] * i+ dbCheckCoefLin[0];

                // Target code after compensation.
                int dbCompTarget = (int)
                    ( i
                    + dbCoefComp[0] * i * i
                    + dbCoefComp[1] * i
                    + dbCoefComp[2]
                    + 0.5);

                // Clamp target code.
                dbCompTarget = Math.Max( 0, Math.Min(MAX_TARGET_CODE, dbCompTarget));

                // Lens position after compensation.
                double dbCompLens = 
                    dbCheckCoefQuad[2] * dbCompTarget * dbCompTarget
                    + dbCheckCoefQuad[1] * dbCompTarget
                    + dbCheckCoefQuad[0];

                // Difference between expected and compensated position.
                double dbError = dbExpectLens - dbCompLens;

                if (dbError > dbMaxError)
                {
                    shErrorTarget = (short)i;
                    dbMaxError = dbError;
                }
            }

            return shErrorTarget;
        }

        /// <summary>
        /// Calculate approximation coefficients
        /// by least squares method.
        /// </summary>
        private bool Polynomial( double[] dbDataX, double[] dbDataY, int numCoef, double[] dbCoef)
        {
            int numData = dbDataX.Length;

            double[,] arrayLSM = new double[numCoef, numCoef + 1];

            // Calculate matrix elements.
            for (int i = 0; i < numCoef; i++)
            {
                for (int j = 0; j < numCoef; j++)
                {
                    for (int k = 0; k < numData; k++)
                    {
                        arrayLSM[i, j] +=
                            Math.Pow(dbDataX[k], i + j);
                    }
                }
            }

            // Calculate right-hand side.
            for (int i = 0; i < numCoef; i++)
            {
                for (int k = 0; k < numData; k++)
                {
                    arrayLSM[i, numCoef] +=
                        Math.Pow(dbDataX[k], i) * dbDataY[k];
                }
            }

            return Gauss(arrayLSM, numCoef, dbCoef);
        }

        /// <summary>
        /// Gaussian elimination.
        /// </summary>
        private bool Gauss( double[,] arrayLSM, int numCoef, double[] dbCoef)
        {
            // Sort.
            for (int i = 0; i < numCoef; i++)
            {
                double dbMax = 0;
                int iPivot = i;

                // Search for the largest row.
                for (int l = i; l < numCoef; l++)
                {
                    double value = Math.Abs(arrayLSM[l, i]);

                    if (dbMax < value)
                    {
                        dbMax = value;
                        iPivot = l;
                    }
                }

                // Replace rows.
                if (iPivot != i)
                {
                    for (int j = 0; j < numCoef + 1; j++)
                    {
                        double dbTemp = arrayLSM[i, j];

                        arrayLSM[i, j] = arrayLSM[iPivot, j];
                        arrayLSM[iPivot, j] = dbTemp;
                    }
                }
            }

            // Forward elimination.
            for (int k = 0; k < numCoef; k++)
            {
                double dbTemp1 = arrayLSM[k, k];

                // Prevent division by zero.
                if (dbTemp1 == 0 ||
                    double.IsNaN(dbTemp1) ||
                    double.IsInfinity(dbTemp1))
                {
                    return false;
                }

                arrayLSM[k, k] = 1;

                for (int j = k + 1; j < numCoef + 1; j++)
                {
                    arrayLSM[k, j] /= dbTemp1;
                }

                for (int i = k + 1; i < numCoef; i++)
                {
                    double dbTemp2 = arrayLSM[i, k];

                    for (int j = k + 1; j < numCoef + 1; j++)
                    {
                        arrayLSM[i, j] -=
                            dbTemp2 * arrayLSM[k, j];
                    }

                    arrayLSM[i, k] = 0;
                }
            }

            // Backward substitution.
            for (int i = numCoef - 1; i >= 0; i--)
            {
                dbCoef[i] = arrayLSM[i, numCoef];

                for (int j = numCoef - 1; i < j; j--)
                {
                    dbCoef[i] -= arrayLSM[i, j] * dbCoef[j];
                }
            }

            return true;
        }

        /// <summary>
        /// Round using AKM rounding rule.
        /// </summary>
        private int AKM_Round(double dbData)
        {
            return (int)Math.Round(
                dbData,
                MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Validate input data.
        /// </summary>
        private bool ValidateData( double[] dbTargetPosi, double[] dbLensPosi, byte[] ucResultCoef)
        {
            return dbTargetPosi != null
                && dbLensPosi != null
                && ucResultCoef != null
                && dbTargetPosi.Length >= 3
                && dbTargetPosi.Length == dbLensPosi.Length
                && ucResultCoef.Length >= 3;
        }
    }
}